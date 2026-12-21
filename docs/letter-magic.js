// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
"use strict";

// Map a rendered character back to the canvas. A textarea doesn't expose
// character rectangles. Its hidden layout twin holds text only during this call.
function characterCell(field, mirror, canvas, index) {
  if (index < 0 || index >= field.value.length || field.value[index] === "\n") return null;
  mirror.style.width = field.clientWidth + "px";
  const line = document.createTextNode(field.value);
  mirror.append(line);
  try {
    const range = document.createRange();
    range.setStart(line, index);
    range.setEnd(line, index + 1);
    const cell = range.getBoundingClientRect();
    const origin = canvas.getBoundingClientRect();
    if (!cell.height) return null;
    return {
      x: cell.left - origin.left + cell.width / 2,
      y: cell.top - origin.top + cell.height / 2,
      w: Math.max(4, cell.width),
      h: cell.height,
    };
  } finally {
    line.remove();
  }
}

// The native LetterDust effect sweeps light under a new glyph and lifts
// scattered fragments from the previous cell on deletion.
function letterMagic(field, mirror, canvas, act, reduced, canCast) {
  const sparks = [];
  let removed, newLine = false;
  const cellAt = (index) => reduced.matches ? null : characterCell(field, mirror, canvas, index);

  field.onkeydown = (e) => {
    newLine = e.key === "Enter" && (e.shiftKey || e.altKey || e.metaKey || e.ctrlKey);
    if (!canCast() || e.key !== "Enter" || e.isComposing || e.keyCode === 229 || newLine) return;
    e.preventDefault();
    if (!e.repeat) act("enter");
  };
  field.onkeyup = field.onblur = () => { newLine = false; };
  field.onbeforeinput = (e) => {
    removed = null;
    if (e.isComposing) return;
    if (canCast() && e.inputType === "insertLineBreak" && !newLine) {
      // A phone keyboard can send a line break without a keydown.
      e.preventDefault();
      act("enter");
    } else if (e.inputType.startsWith("delete")) {
      const back = e.inputType.endsWith("Backward") && field.selectionStart === field.selectionEnd;
      removed = cellAt(field.selectionStart - (back ? 1 : 0));
    }
  };
  function pulse(back) {
    const cell = back ? removed : cellAt(field.selectionEnd - 1);
    if (cell) {
      if (sparks.length === 8) sparks.shift();
      const count = back ? 44 : 10;
      sparks.push({
        ...cell, back, start: performance.now(),
        grains: Array.from({ length: count }, () => [Math.random(), Math.random(), Math.random()]),
      });
    }
    act(back ? "back" : "tap");
  }
  field.oninput = (e) => {
    if (e.isComposing) return;
    if (e.inputType.startsWith("delete")) pulse(true);
    else if (e.inputType.startsWith("insert") && e.inputType !== "insertLineBreak") pulse(false);
    removed = null;
  };
  field.oncompositionend = (e) => {
    if (e.data) pulse(false);
  };
  function reset() {
    sparks.length = 0;
    removed = null;
  }

  const g = canvas.getContext("2d");
  function glow(x, y, size, strength) {
    const light = g.createRadialGradient(x, y, 0, x, y, size);
    light.addColorStop(0, "#ffdc8f");
    light.addColorStop(0.32, "#a162ffa1");
    light.addColorStop(1, "#7d38ff00");
    g.globalAlpha = clamp(strength);
    g.fillStyle = light;
    g.fillRect(x - size, y - size, size * 2, size * 2);
  }
  function inscribe({ x, y, w, h }, t, power) {
    const base = y + h * 0.42;
    const head = x + w * (0.96 * smooth((t + 0.1) / 0.42) - 0.48);
    const tail = x + w * (0.88 * smooth((t - 0.24) / 0.76) - 0.48);
    glow(head, base, h * 0.55, power * 0.65);
    g.globalAlpha = clamp(power);
    g.beginPath();
    g.moveTo(tail, base);
    g.lineTo(head, base);
    g.lineWidth = 2;
    g.strokeStyle = "#ffbb54";
    g.stroke();
    g.lineWidth = 0.88;
    g.strokeStyle = "#fff8e2";
    g.stroke();
    star(g, head, base, (h / 22) * (2.2 + 1.6 * Math.sin(Math.PI * t)), "#fff2be", power);
  }
  function paint(now, intensity) {
    if (!sparks.length) return false;
    g.save();
    g.translate(-field.scrollLeft, -field.scrollTop);
    g.lineCap = "round";
    for (let i = sparks.length - 1; i >= 0; i--) {
      const item = sparks[i];
      const { x, y, w, h, back, start, grains } = item;
      const t = clamp((now - start) / (back ? 365 : 216));
      if (t === 1) {
        sparks.splice(i, 1);
        continue;
      }
      const power = intensity * (1 - smooth((t - 0.16) / 0.84));
      if (back) glow(x, y, h * 0.68, power * (1 - smooth(t / 0.4)));
      else inscribe(item, t, power);
      const f = back ? 1 - Math.exp(-3.22 * t) : 1 - smooth(t);
      grains.forEach(([a, b, c], j) => {
        const angle = 6.28 * c + (back ? t : f * 2.4);
        const dx = back ? (0.12 + 0.71 * b) * Math.cos(angle) + 0.23 : 0.6 * Math.cos(angle);
        const px = x + (a - 0.5) * w + h * (dx * f + (back ? t * t * c * 0.58 : 0));
        const py = back
          ? y + h * ((b - 0.5) * 0.6 + f * Math.sin(angle) * 0.42 - (0.52 + 1.71 * c) * t ** 1.21)
          : y + h * (0.42 - (0.26 + 0.82 * b) * f - 0.085 * Math.sin(7 * c + 4 * f));
        const hue = ["#ffe192", "#c8a0ff", "#98eaff", "#976aff"][j % 4];
        if (j % 13 === 0) {
          star(g, px, py, 1.2 + 2.4 * a, hue, power);
        } else {
          g.strokeStyle = hue;
          g.globalAlpha = clamp(power);
          g.lineWidth = 0.7 + a;
          g.beginPath();
          g.moveTo(px, py);
          g.lineTo(px - dx * 1.6, py + (back ? 2.8 : 0.6) * c);
          g.stroke();
        }
      });
    }
    g.restore();
    return sparks.length > 0;
  }
  return { reset, paint };
}
