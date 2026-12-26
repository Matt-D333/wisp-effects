// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Canvas translations of LetterDust, Marks.Letter and EdgeCanvas.Seed.
// This file draws from coordinates and age alone. No input or DOM listeners.
(() => {
  "use strict";
  const {min, max, sin, cos, PI, imul} = Math;
  const unit = x => max(0, min(1, x));
  function ease(x) {
    x = unit(x);
    return x * x * (3 - 2 * x);
  }
  function seed(i) {
    let n = imul(i, 0x9e3779b9);
    n = imul(n ^ n >>> 16, 0x21f0aaad);
    n = imul(n ^ n >>> 15, 0x735a2d97);
    return ((n ^ n >>> 15) >>> 8) / 16777216;
  }
  function rand(i) {
    let n = (imul(i, 0x9e3779b1) + 0x62827b41) | 0;
    n = imul(n ^ n >>> 16, 0x7feb352d);
    n = imul(n ^ n >>> 15, 0x846ca68b);
    return ((n ^ n >>> 16) & 65535) / 65536;
  }

  function line(c, x, y, xx, yy, w, color, a) {
    if (a < .005 || w <= 0) return;
    c.globalAlpha = min(1, a);
    c.strokeStyle = color;
    c.lineWidth = w;
    c.beginPath();
    c.moveTo(x, y);
    c.lineTo(xx, yy);
    c.stroke();
  }
  function dot(c, x, y, r, color, a) {
    if (a < .005 || r <= 0) return;
    c.globalAlpha = min(1, a);
    c.fillStyle = color;
    c.beginPath();
    c.arc(x, y, r, 0, PI * 2);
    c.fill();
  }
  function glow(c, x, y, r, color, a) {
    if (a < .006 || r < .25) return;
    const g = c.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, color);
    g.addColorStop(.2, color + "a6");
    g.addColorStop(.45, color + "42");
    g.addColorStop(.75, color + "0a");
    g.addColorStop(1, color + "00");
    c.globalAlpha = min(1, a);
    c.fillStyle = g;
    c.fillRect(x - r, y - r, 2 * r, 2 * r);
  }
  function star(c, x, y, r, a, angle, light, warm = true) {
    if (a < .015 || r <= 0) return;
    const dark = warm ? "#9f3d0d" : "#4a14a3";
    const tint = warm ? "#ffc05b" : "#bd81ff";
    glow(c, x, y, r * 2.1, dark, (light ? .74 : .53) * a);
    glow(c, x, y, r * 1.31, tint, .97 * a);
    c.lineCap = "butt";
    for (let j = 0; j < 4; j++) {
      const f = angle + j * PI * .5, length = r * (j % 2 ? 1.06 : 1.38);
      const dx = length * cos(f), dy = length * sin(f);
      line(c, x, y, x + dx, y + dy, max(.76, r * .24), light ? dark : tint, .69 * a);
      line(c, x, y, x + .81 * dx, y + .81 * dy, max(.72, r * .105), "#fffef6", a);
      if (r > 4) line(c, x, y, x + r * .43 * cos(f + PI / 4), y + r * .43 * sin(f + PI / 4),
                      max(.72, r * .105), "#fffef6", a);
    }
    dot(c, x, y, r * .235, "#fffef6", a);
    c.lineCap = "round";
  }

  function curve(c, x, y, a, b, d, e, xx, yy, width, color, opacity) {
    if (opacity <= .005 || width <= .005) return;
    c.globalAlpha = unit(opacity);
    c.strokeStyle = color;
    c.lineWidth = width;
    c.beginPath();
    c.moveTo(x, y);
    c.bezierCurveTo(a, b, d, e, xx, yy);
    c.stroke();
  }
  function facet(c, x, y, p, q, tx, ty, color, opacity) {
    if (opacity < .008) return;
    c.globalAlpha = unit(opacity);
    c.fillStyle = color;
    c.beginPath();
    c.moveTo(x, y);
    c.lineTo(p, q);
    c.lineTo(tx, ty);
    c.fill();
  }

  function letter(c, theme, p, t, power, light) {
    if (t < 0 || t >= 1) return;
    c.save();
    c.translate(.5, .5);
    c.lineCap = "round";
    const artist = Wisp.themes[theme];
    const a = theme === "magic" || artist.ownFade ? power :
        power * ease((t + .075) / .18) * (1 - ease((t - .17) / .83));
    artist.ink(c, p, t, a, ease(t), light);
    c.restore();
  }
  Wisp.themes = Object.create(null);
  Wisp.ink = {unit, ease, seed, rand, line, dot, glow, star, curve, facet, letter, createMS : 216, eraseMS : 365};
})();
