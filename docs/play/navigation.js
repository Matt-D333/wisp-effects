// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// One moving point follows the real insertion position. Timing and reach
// come from NavigationMotion.cs. The renderer only ever sees geometry.
(() => {
  "use strict";
  const {ease, unit, line, glow, curve, dot, rand} = Wisp.ink;
  const {min, max, sin, cos, PI} = Math;
  const head = (p, t) => ({
    x : p.x + (p.to.x - p.x) * t,
    y : p.y + (p.to.y - p.y) * t
  });
  const progress = (p, now) => ease((now - p.start) / p.span / (p.page ? 1 : .41));

  function landed(c, brush, p, age, light, vivid) {
    const u = unit((age - .33) / .67);
    if (u <= 0 || u >= 1) return;
    const open = 1 - (1 - u) ** 2;
    const alpha = ease(u / .23) * (1 - ease((u - .23) / .77)) * (vivid ? 1 : .84);
    const r = p.s * (p.jump ? 1 : .81) * (vivid ? 1 : .89);
    const {x, y} = p.to;
    const count = p.jump ? 7 : 4;
    glow(c, x, y, 12 * r, brush.shade, .7 * alpha);
    glow(c, x, y, 7 * r, brush.tint, alpha);
    for (let i = 0; i < count; i++) {
      const angle = (i + .22 * rand(i + 16)) * 2 * PI / count - .58;
      const dx = cos(angle) * (p.x > x ? -1 : 1), dy = .74 * sin(angle);
      const reach = r * (2 + (5 + 8 * rand(i + 3)) * open);
      brush.mark(c, x + dx * reach, y + dy * reach, angle, r * (1.42 - .63 * u), alpha, light);
    }
    dot(c, x, y, 1.45 * r, "#ffffff", alpha);
  }

  function follow(c, brush, p, now, intensity, light) {
    const age = (now - p.start) / p.span;
    const {s, page} = p, faint = intensity === 0;
    const u = progress(p, now), {x, y} = head(p, u);
    const dx = p.to.x - p.x, dy = p.to.y - p.y, d = max(.001, Math.hypot(dx, dy));
    const nx = dx / d, ny = dy / d;
    const settle = faint || page ? 0 : ease((age - .4) / .49);
    const tail = min(d * u, s * (faint ? 5 : page ? 104 : 56)) * (1 - .92 * settle);
    const power = faint ? .4 : intensity === 2 ? 1 : page ? .84 : .93;
    const a = power * (page ? ease(age / .22) * (1 - ease((age - .68) / .32))
                            : 1 - ease((age - .39) / .61));
    if (!faint && !page && tail > .4) {
      const back = .82 * tail;
      const bow = brush.straight ? 0 : min(back * .25, 3.2 * s) * (1 - settle);
      const tx = x - nx * back, ty = y - ny * back;
      const ax = x - .29 * nx * back + ny * bow, ay = y - .29 * ny * back - nx * bow;
      const bx = x - .65 * nx * back - ny * bow, by = y - .65 * ny * back + nx * bow;
      curve(c, x, y, ax, ay, bx, by, tx, ty, 2 * s, brush.shade, .42 * a);
      curve(c, x, y, ax, ay, bx, by, tx, ty, .65 * s, "#fff7de", .67 * a);
    }
    const count = page ? 20 : 10;
    let px = x, py = y;
    for (let k = 1; k <= count && tail > .3; k++) {
      const q = k / count;
      const b = brush.straight ? 0 : sin(q * PI) * s * (rand(k + 17) - .5) * 1.6;
      const xx = x - nx * tail * q - ny * b, yy = y - ny * tail * q + nx * b;
      const f = a * (1 - q);
      line(c, px, py, xx, yy, 2.7 * s, brush.shade, f * .75);
      line(c, px, py, xx, yy, .93 * s, k < 4 && !light ? "#fff7de" : brush.tint, f);
      if (!faint && k % (page ? 4 : 3) === 0) {
        const d = (k % 3 === 1 ? -1 : 1) * s * (1.31 + rand(k * 17 + 59));
        brush.mark(c, xx - ny * d, yy + nx * d, Math.atan2(ny, nx) - .32, s, f, light);
      }
      px = xx;
      py = yy;
    }
    glow(c, x, y, 8.2 * s, light ? brush.shade : brush.tint, .75 * a);
    brush.mark(c, x, y, Math.atan2(dy, dx) + .49 * sin(4.2 * u), 2.46 * s, a, light);
    if (!page && !faint) landed(c, brush, p, age, light, intensity === 2);
  }

  function outline(c, brush, selected, now, intensity, light) {
    const age = (now - selected.start) / 3.5;
    const fade = (1 - ease((age - .74) / .26)) * [.44, .8, 1][intensity];
    for (const [i, box] of selected.boxes.entries()) {
      const {left, right, top, bottom} = box;
      const s = min(1.5, (bottom - top) / 22);
      const offset = (.5 - .5 * cos(2.35 * (now - selected.start) + i * .34)) * (right - left);
      if (brush.selection) {
        brush.selection(c, box, left + offset, s, fade * (i ? .77 : 1), selected.dir, !i, light);
        continue;
      }
      for (const dir of [-1, 1]) {
        const y = dir === 1 ? bottom : top;
        const x = dir === 1 ? left + offset : right - offset;
        line(c, left, y, right, y, 2.4 * s, brush.shade, .43 * fade);
        line(c, left, y, right, y, .94 * s, light ? brush.shade : brush.tint, fade);
        glow(c, x, y, 7 * s, brush.tint, fade * .88);
        brush.mark(c, x, y, dir * .36, s * 1.7, fade, light);
      }
    }
  }

  Wisp.Navigation = class {
    clear() { this.stroke = this.selected = null; }
    travel(from, to, jump, now) {
      if (!from || !to || (from.x === to.x && from.y === to.y)) return;
      const s = to.s, prior = this.stroke;
      if (prior && !prior.page && now < prior.start + prior.span)
        from = head(prior, progress(prior, now));
      const dx = from.x - to.x, dy = from.y - to.y;
      const f = min(1, s * (jump ? 72 : 27) / max(1, Math.hypot(dx, dy)));
      this.stroke = {x : to.x + dx * f, y : to.y + dy * f, to, s, jump, start : now,
                     span : jump ? .320 : .230};
    }
    turn(dir, w, h, now) {
      const p = this.stroke;
      if (p && p.dir === dir && now - p.start < .255 * .79) return;
      const d = dir * min(.38 * h, 240), x = w - 9;
      this.stroke = {page : true, dir, x, y : h / 2 - d, to : {x, y : h / 2 + d},
                     s : 1, start : now, span : .255};
    }
    select(boxes, start, dir) { this.selected = boxes.length ? {boxes, start, dir} : null; }
    active() { return !!(this.stroke || this.selected); }
    draw(c, id, now, intensity, light, sx, sy) {
      const brush = Wisp.themes[id].caret;
      if (this.selected && now - this.selected.start >= 3.5) this.selected = null;
      if (this.stroke && now - this.stroke.start >= this.stroke.span) this.stroke = null;
      if (!this.active()) return;
      c.save();
      c.lineCap = "round";
      if (this.selected) outline(c, brush, this.selected, now, intensity, light);
      if (this.stroke) {
        if (this.stroke.page) c.translate(sx, sy);
        follow(c, brush, this.stroke, now, intensity, light);
      }
      c.restore();
    }
  };
})();
