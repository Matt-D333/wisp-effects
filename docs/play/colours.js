// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Wildfire uses two anchors along a red → yellow → white ramp. These values
// also work in Studio. See ColourRecipe.cs for the matching desktop formula.
(() => {
  "use strict";
  const presets = {
    Original : [0, 60, 100], Glacier : [226, 178, 100], Orchid : [257, 316, 100],
    Aurora : [158, 78, 96], Rose : [334, 15, 90], Ash : [0, 60, 0]
  };
  const names = Object.keys(presets);
  const matches = (a, b) => a.every((v, i) => b[i] === v);
  function hue(h) {
    const t = Math.round(h % 60 * 255 / 60);
    return [[255, t, 0], [255 - t, 255, 0], [0, 255, t], [0, 255 - t, 255],
            [t, 0, 255], [255, 0, 255 - t]][Math.floor(h / 60)];
  }
  function matrix([low, high, strength]) {
    const base = hue(low), tips = hue(high), p = strength / 100, q = 1 - p;
    return base.map((v, i) => {
      const a = v / 255, b = tips[i] / 255;
      return [p * a + .30 * q, p * (b - a) + .59 * q, p * (1 - b) + .11 * q, 0, 0];
    });
  }
  const rgb = triplet => "rgb(" + triplet.join(",") + ")";
  const paint = (m, r, g, b) => m.map(([u, v, w]) =>
    Math.max(0, Math.min(255, Math.round(u * r + v * g + w * b))));
  const ramp = m => "linear-gradient(116deg," + rgb(paint(m, 197, 27, 12)) + "," +
    rgb(paint(m, 255, 184, 27)) + " 65%," + rgb(paint(m, 255, 246, 169)) + ")";
  function filter(id, mix, nodes) {
    const custom = !matches(mix, presets.Original), m = matrix(mix);
    if (custom) document.getElementById(id + "Matrix").setAttribute("values", m.flat().join(" ") + " 0 0 0 1 0");
    for (const node of nodes) node.style.filter = custom ? "url(#" + id + "-filter)" : "";
  }

  Wisp.colours = ({$, stop, quiet, outside, theme, update}) => {
    const dialog = $("colours"), canvas = $("flames"), keep = $("keepMix");
    const root = document.documentElement;
    const card = document.querySelector('[data-theme="warlord"] img');
    const inputs = ["emberHue", "flameHue", "vibrance"].map($);
    const choices = names.map(name => {
      const button = document.createElement("button");
      button.type = "button";
      button.textContent = name;
      button.style.setProperty("--ramp", ramp(matrix(presets[name])));
      button.onclick = () => load(presets[name]);
      $("swatches").append(button);
      return button;
    });
    let applied = presets.Original, linked = false, frame = 0, still = false, pointer = false;
    const current = () => inputs.map(control => control.valueAsNumber);
    const isFire = () => theme() === "warlord";

    // Only colour the layers Wisp draws. Leave the writing field and the
    // accessible player controls outside the filter, including in light mode.
    function show() {
      const use = isFire() ? applied : presets.Original;
      const artwork = [card];
      if (isFire()) artwork.push($("land"), $("ink"));
      if (isFire() && !quiet()) artwork.push($("rim"));
      filter("fire", applied, artwork);
      if (!isFire()) $("land").style.filter = $("ink").style.filter = "";
      if (!isFire() || quiet()) $("rim").style.filter = "";
      // The player replaces stills and video on every scene change.
      filter("film", use, [$("frame")]);
      const m = matrix(use);
      for (const dot of document.querySelectorAll(".colours i")) dot.style.background = ramp(m);
      const light = root.classList.contains("light");
      for (const prop of ["--accent", "--tone", "--wash", "--sheet"]) root.style.removeProperty(prop);
      if (!matches(use, presets.Original)) {
        // Mix from a neutral floor so even full blue remains legible on dark paper.
        root.style.setProperty("--accent", rgb(light ? paint(m, 111, 58, 19) : paint(m, 255, 205, 158)));
        root.style.setProperty("--tone", rgb(light ? paint(m, 101, 45, 18) : paint(m, 255, 232, 193)));
        root.style.setProperty("--wash", paint(m, 216, 62, 16).join(","));
        root.style.setProperty("--sheet", rgb(light ? paint(m, 255, 252, 249) : paint(m, 30, 17, 15)));
      }
    }
    function read(options) {
      // A bookmark can restore only these three numbers. Never apply
      // arbitrary CSS, query strings or settings from an incoming link.
      const hit = /^colours=(\d{1,3})-(\d{1,3})-(\d{1,3})$/.exec(options);
      const values = hit && hit.slice(1).map(Number);
      linked = !!values && values[0] < 360 && values[1] < 360 && values[2] <= 100;
      applied = linked ? values : presets.Original;
      show();
    }
    const suffix = () => linked && isFire() ? "?colours=" + applied.join("-") : "";

    function adjust() {
      const mix = current(), m = matrix(mix);
      filter("preview", mix, [canvas]);
      const name = names.find(key => matches(mix, presets[key]));
      $("colourName").textContent = name || "Your mix";
      choices.forEach((button, i) => button.setAttribute("aria-pressed", names[i] === name));
      inputs.forEach((input, i) => {
        const value = mix[i] + (i === 2 ? "%" : "°");
        input.nextElementSibling.textContent = value;
        input.setAttribute("aria-valuetext", value);
        input.style.setProperty("--thumb", i === 2 ? rgb(paint(m, 255, 112, 24)) : rgb(hue(mix[i])));
      });
      const rich = matrix([mix[0], mix[1], 100]);
      inputs[2].style.setProperty("--track", "linear-gradient(90deg,#888," + rgb(paint(rich, 255, 112, 24)) + ")");
    }
    function load(values) {
      inputs.forEach((input, i) => input.value = values[i]);
      adjust();
    }
    function hint() {
      $("mixHint").textContent = keep.checked
        ? "Apply, then bookmark this page to keep the three numbers."
        : "Try the same numbers in Wisp for Windows.";
    }
    for (const input of inputs) input.oninput = adjust;
    keep.onchange = hint;

    // One small slice of the actual charge artwork. No cues, media or
    // timers are needed for the static preview.
    let last = 0;
    function draw(seconds) {
      const c = canvas.getContext("2d"), w = canvas.width, h = canvas.height;
      c.clearRect(0, 0, w, h);
      c.save();
      c.translate(w, h);
      c.rotate(Math.PI);
      Wisp.rim.band(c, "warlord", w, h, 2, 1, 3.3 + seconds, .7, 0, false, 1.12);
      c.restore();
    }
    function tick(now) {
      frame = 0;
      if (!dialog.open || outside() || still || quiet()) return;
      if (now - last > 32) {
        last = now;
        draw(now / 1000);
      }
      frame = requestAnimationFrame(tick);
    }
    function motion() {
      cancelAnimationFrame(frame);
      frame = 0;
      if (!dialog.open) return;
      $("colourMotion").hidden = quiet();
      $("colourMotion").textContent = still ? "Play" : "Pause";
      $("colourMotion").setAttribute("aria-label", $("colourMotion").textContent + " colour preview");
      if (!outside() && !quiet() && !still) frame = requestAnimationFrame(tick);
    }
    $("colourMotion").onclick = () => {
      still = !still;
      motion();
    };
    for (const button of document.querySelectorAll(".colours")) {
      button.onclick = e => {
        stop();
        pointer = e.detail > 0;
        keep.checked = linked;
        hint();
        load(applied);
        draw(0);
        dialog.showModal();
        motion();
      };
    }
    $("applyColours").onclick = () => {
      applied = current();
      linked = keep.checked;
      show();
      update();
      dialog.close();
      if (pointer && !$("live").hidden && matchMedia("(pointer:fine)").matches)
        $("writing").focus({preventScroll:true});
    };
    $("dismissColours").onclick = () => dialog.close();
    dialog.onclose = motion;
    return {show, read, suffix, motion};
  };
})();
