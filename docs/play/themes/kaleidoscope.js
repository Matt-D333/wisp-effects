// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Optics and timing correspond to Kaleidoscope.cs and KaleidoscopeInk.cs.
(() => {
  "use strict";
  const {abs, min, max, sin, cos, ceil, floor, round, PI} = Math;
  const {ease, unit, rand, line, dot, glow} = Wisp.ink;
  const white = 0xfffbef, tau = 2 * PI;
  const stops = [0x4000df, 0x7640fe, 0xd034ff, 0xff218a, 0xff6356,
                 0xffcf47, 0xdcff78, 0x20ffdb, 0x17d1ff, 0x1857ff];
  const rb = 0xff00ff, green = 0xff00;
  function mix(a, b, t) {
    const f = floor(unit(t) * 256), r = 256 - f;
    return ((((a & rb) * r + (b & rb) * f) >>> 8) & rb) |
           ((((a & green) * r + (b & green) * f) >>> 8) & green);
  }
  const palette = Uint32Array.from({length : 1024}, (_, i) => {
    const t = i * stops.length / 1024, k = floor(t);
    return mix(stops[k], stops[(k + 1) % stops.length], t - k);
  });
  const hue = t => palette[floor(t * 1024) & 1023];
  const hex = rgb => "#" + rgb.toString(16).padStart(6, "0");

  function glitter(c, x, y, r, theta, tint, a, light) {
    const color = hex(hue(tint));
    const dx = r * cos(theta), dy = r * sin(theta);
    const core = light ? "#421397" : "#fffbef";
    glow(c, x, y, 2.2 * r, color, a * .81);
    line(c, x - dx, y - dy, x + dx, y + dy, .32 + r * .17, color, a);
    line(c, x + .71 * dy, y - .71 * dx, x - .71 * dy, y + .71 * dx, .28 + r * .11, core, a);
    dot(c, x, y, .14 + .19 * r, "#fffbef", a);
  }

  function splinter(c, x, y, angle, length, w, tint, a, light) {
    const dx = length * cos(angle), dy = length * sin(angle);
    const x0 = x - .71 * dx, y0 = y - .71 * dy;
    const x1 = x - w * sin(angle), y1 = y + w * cos(angle);
    const x2 = x + dx, y2 = y + dy;
    c.beginPath();
    c.moveTo(x0, y0);
    c.lineTo(x1, y1);
    c.lineTo(x2, y2);
    c.globalAlpha = min(1, a * .94);
    c.fillStyle = hex(mix(hue(tint), 0x1c066d, light ? .52 : .28));
    c.fill();
    c.beginPath();
    c.moveTo(x0, y0);
    c.lineTo(x + .64 * w * sin(angle), y - .64 * w * cos(angle));
    c.lineTo(x2, y2);
    c.globalAlpha = min(1, a * .82);
    c.fillStyle = hex(hue(tint + .32));
    c.fill();
    line(c, x0, y0, x1, y1, .27 + w * .2, hex(mix(hue(tint), 0x1d0c75, .4)), a * .82);
    line(c, x2, y2, x1, y1, .31 + w * .18, hex(mix(hue(tint + .17), white, .64)), a);
    line(c, x2, y2, x0, y0, .27 + w * .08, "#fffbef", .64 * a);
  }

  function ink(c, mark, u, a, turn, light) {
    if (a < .01) return;
    const {y, h, w, salt, back} = mark;
    const x = mark.x + (back ? 0 : .13 * w);
    const phase = rand(salt), tint = .38 + phase * .98 + .26 * u, s = h / 22;
    const contact = 1 - ease((u - .08) / .51);
    glow(c, x, y + .17 * h, .62 * h, hex(hue(tint)), a * contact * (back ? .49 : .36));
    if (!back) {
      const cx = x + w * (.28 - .49 * turn), cy = y + h * (.38 - .09 * turn);
      const brightness = a * (1 - ease((u - .17) / .52));
      for (let j = -1; j <= 1; j++) {
        const f = .27 + .075 * j;
        const end = cy - h * (.09 + .194 * j) * (.55 + 1.04 * turn);
        c.beginPath();
        c.moveTo(cx - .38 * h, cy - h * f * turn);
        c.bezierCurveTo(cx - .23 * h, cy, cx - .1 * h, cy - h * .04, cx, cy);
        c.lineWidth = s * (.53 + .38 * contact);
        c.strokeStyle = hex(hue(tint + j * .17));
        c.globalAlpha = min(1, brightness * .58);
        c.stroke();
        line(c, cx, cy, cx + h * f, end, s * .71, hex(hue(tint + j * .24)), .93 * brightness);
      }
      glitter(c, cx, cy, s * (1.74 + 2.85 * contact), -.2 - u, tint + .15, a, light);
    }
    for (let i = 0; i < (back ? 17 : 9); i++) {
      const z = rand(salt + 23 * i), p = rand(salt + 17 * i + 5);
      const f = ease((u - .095 * p) / (.7 + .23 * z));
      const theta = 2.37 * i + phase * tau + (back ? 2.2 : -.65) * f;
      const span = back ? .31 + 1.12 * sin(f * 2.43) : .24 + .54 * f;
      const xx = x + cos(theta) * h * span * (.48 + .45 * z);
      const yy = y + sin(theta) * h * span * .47 + h * (back ? .14 - 1.39 * f : .22 - .79 * f);
      const size = s * (.72 + 1.93 * p) * (1 - .51 * f);
      const color = tint + .79 * z - .29 * f;
      const alpha = a * (.75 + .25 * p) * (back ? 1 : .91);
      if (p > .78) glitter(c, xx, yy, 1.21 * size, theta, color, alpha, light);
      else splinter(c, xx, yy, theta + 1.9 * f, size * (back ? 2.28 : 1.35), .69 * size, color, alpha, light);
    }
  }

  // A ribbon samples one row of this thin-film table along its signed normal.
  function film() {
    const line = [0, .058, .11, .18, .23, .32, .42, .55, .62, .69, .79, .89, .93, 1];
    const turn = [.04, .02, .02, .06, .08, .11, .20, .22, .21, .23, .42, .46, .47, .53];
    const shine = [0, .64, .02, -.18, -.02, -.27, -.55, -.62, -.21, -.31, -.26, .07, .76, .36];
    const opacity = [0, .94, .88, .72, .7, .63, .54, .41, .65, .56, .52, .81, .98, 0];
    const data = new Uint32Array(128 * 128);
    for (let i = 0, k = 0; i < 128; i++) {
      const t = i / 127;
      while (line[k + 1] < t) k++;
      const u = (t - line[k]) / (line[k + 1] - line[k]);
      const at = values => values[k] + (values[k + 1] - values[k]) * u;
      const h = at(turn), shade = at(shine), a = at(opacity) * 255 << 24;
      for (let j = 0; j < 128; j++) {
        data[j * 128 + i] = a | mix(hue(j / 128 + h), shade > 0 ? white : 0x130343, abs(shade) * .88);
      }
    }
    return data;
  }

  let diffraction;
  class Prism extends Wisp.Surface {
    silk(x, y, width, color, alpha) {
      const b = y * this.scale - .5, r = width * this.scale + .72;
      const end = min(this.height - 1, floor(b + r));
      const f = 1 / (r * r);
      for (let j = max(0, ceil(b - r)); j <= end; j++) {
        const q = max(0, 1 - (j - b) * (j - b) * f);
        this.blend(x + this.width * j, color, 255 * alpha * q * q);
      }
    }

    sheet(x, mid, w, tint, alpha) {
      if (alpha <= .005) return;
      const r = abs(w) * this.scale + .92, y = mid * this.scale - .5;
      const first = max(0, ceil(y - r)), end = min(this.height - 1, floor(y + r));
      const row = (floor(tint * 128) & 127) * 128;
      const step = (w < 0 ? -63 : 63) / r, fill = unit((r - 1) / 5);
      let v = 63.5 + (first - y) * step;
      for (let j = first; j <= end; j++, v += step) {
        const color = diffraction[row + floor(v)];
        this.blend(x + this.width * j, color, (color >>> 24) * alpha * fill);
      }
      this.silk(x, mid + .9 * w, .98 - .51 * fill, hue(tint + .47), alpha * .88);
      this.silk(x, mid - .87 * w, .87 - .51 * fill, mix(hue(tint), white, .24), alpha * .81);
    }

    // Deform the ray before reflection so all six facets follow a single fold.
    lens(x, y, radius, phase, tint, opening, alpha) {
      if (alpha < .012 || radius < .38) return;
      this.light(x, y, radius * 1.38, hue(tint + .09), .48 * alpha);
      const sx = x * this.scale - .5, sy = y * this.scale - .5, r = radius * this.scale;
      const turn = .42 * sin(phase) + .31 * phase, co = cos(turn) / r, si = sin(turn) / r;
      const x0 = max(0, floor(sx - r)), x1 = min(this.width - 1, ceil(sx + r));
      const y0 = max(0, floor(sy - r)), y1 = min(this.height - 1, ceil(sy + r));
      const bevel = .51 + .09 * cos(phase * .81);
      const fire = .11 * sin(phase * 1.1), twist = .59 * sin(phase * .75) + .62 * opening;
      for (let j = y0; j <= y1; j++) {
        let u = (x0 - sx) * co + (j - sy) * si, v = (j - sy) * co - (x0 - sx) * si;
        for (let i = x0; i <= x1; i++, u += co, v -= si) {
          const d = u * u + v * v;
          if (d > 1) continue;
          const spin = (d - .4) * twist, taper = 1 - spin * spin * .48;
          let f = abs(u * taper - v * spin), g = abs(v * taper + u * spin);
          if (g > f * .577350269) {
            const h = f * .5 + .866025404 * g;
            g = abs(g * .5 - .866025404 * f);
            f = h;
          }
          const left = f * .5 - .866025404 * g, inside = f * .866025404 + g * .5;
          const a1 = abs(f - bevel + g * .42) + g * 1.93;
          const a2 = abs(inside - .42 - fire + left * .78) + left * 2.11;
          const crystal = min(a1, a2), edge = unit((.54 - crystal) * r * .47);
          const hole = unit((d - opening * .25) * 12);
          if (!edge || !hole) continue;
          const glint = unit(1.05 - r * abs(crystal - .25) * .45);
          const seam = unit(1.16 - r * abs(a1 - a2) * .49);
          const field = a1 > a2 ? inside * .57 + .21 : .01 - f * .39;
          const h1 = tint + field + .21 * (g + left) + .6 * crystal;
          let color = mix(hue(h1), 0x10083e, .64 - crystal * .85);
          color = mix(color, hue(tint + field + .41), unit(1.33 - r * abs(a1 - .39) * .69));
          this.blend(j * this.width + i, mix(color, white, .86 * glint * glint + .42 * seam),
                     alpha * edge * hole * (188 + 66 * glint));
        }
      }
      this.light(x, y, radius * .25, hue(tint + .45), .94 * alpha * (1 - opening));
      this.light(x, y, radius * .098, white, alpha * (1 - opening));
    }
  }

  function sheets(s, range, q, power, beat, kick, rise, fold, t, tint, live, vertical) {
    const half = .5 * s.length;
    const lift = 6 + 10 * q + 7 * power + .67 * beat, f0 = .57 * cos(t * .59);
    const pulse = (1 + .036 * beat + .23 * kick) * (.31 + .69 * q);
    const freq = tau / (247 + 21 * cos(.23 * t));
    const centerLight = lift + 2 + 2.6 * sin(-t * .78 + f0) + 52 * rise + 4 * kick;
    const end = min(s.width, ceil((half + range) * s.scale));
    for (let i = floor(s.width / 2); i < end; i++) {
      const d = (i + .5) / s.scale - half, clearance = half - d;
      const taper = ease((clearance - (vertical ? 0 : 44)) / 62);
      let gain = live * ease((range - d) / 38);
      if (!vertical) gain *= ease((clearance - 28) / 35);
      if (gain < .005) continue;
      let p = d * freq;
      p += fold * (.45 * sin(p * .81 + .96 * t) - .16 * sin(2.1 * p - .6 * t));
      p += (1 - .71 * fold) * (.16 * sin(2 * p + t * .73) + .094 * cos(3.47 * p - t * .41));
      const wave = cos(p), e = sin(1.71 * p - t * .78 + f0);
      const a = cos(p * .54 + t * .65 + .48 * e), b = sin(p * 1.265 - t * .45 + .65 * wave);
      const winding = cos(2 * p - .29 * t + .46 * b);
      let center = lift + pulse * (4.29 * e + 2.81 * wave + 1.65 * winding);
      center += rise * (33 + 8 * a + 11 * e + 11 * wave) + kick * q * (2 + b);
      center += (centerLight - center) * (1 - ease(d / (21 + 67 * rise))) * power;
      center = 15 + (center - 15) * taper;
      const layer = (7.25 + 1.78 * b + 3.85 * rise) * pulse * taper;
      const h = tint + (.046 * p + .13 * e + .07 * wave + .08 * a) * taper;
      const turn = fold * (1.45 + .55 * winding);
      const w = layer * ((b + .57 * wave) * (1 - turn) + .18 * cos(7.2 * p + 2 * a));
      const v = layer * ((a - .69 * b) * (1 - 1.73 * fold) + .16 * sin(5.6 * p + 3 * b));
      const angle = layer * fold * (1.26 + .53 * b + .29 * e);
      const top = center + layer * (.94 * a - .53 * b + .19 * sin(11 * p + a + t * .62)) - angle;
      const low = center - layer * (1.21 * a + .68 * winding + .12 * cos(14 * p + b - t)) + angle;
      if (vertical && clearance < 15) {
        const bridge = ease(clearance / 15);
        s.silk(i, center, 3.6, hue(tint), gain * .4 * (1 - bridge));
        s.silk(i, center, .86, mix(hue(tint), white, .43), gain * .99 * (1 - bridge));
        gain *= bridge;
      }
      const strength = gain * (.68 + .28 * power + .33 * kick);
      if (fold > .004) {
        const f = sin(t * .31 + p * 2.14), bend = cos(p * 1.43 - t + f);
        const dx = layer * (1.49 + 1.48 * bend) * fold;
        const mid = center + dx, size = layer * (.96 * f + .38) * fold, alpha = gain * fold;
        s.sheet(i, mid, size, h + .71 + bend * .21, alpha * (.73 + .16 * f));
        s.silk(i, center - dx * .83, .67, hue(h + .34), alpha * (.46 + .23 * f));
        s.silk(i, mid + size * 1.47, .57, mix(hue(h + .38), white, .31), alpha * (.74 - .21 * f));
      }
      if (power > 0 && taper > 0) {
        const fan = cos(1.52 * p + .49 * t), curve = sin(2.88 * p + fan + t * .24);
        const y = center + (1.06 + .62 * fan + .62 * curve) * layer, alpha = power * gain * taper;
        const light = alpha * (.56 + .34 * curve - .1 * fan);
        s.silk(i, y, 1.77 + .65 * curve, hue(h + .24), light * .5);
        s.silk(i, y, .41, mix(hue(h + .27), white, .26), light);
        const crease = .5 + .5 * sin(12.2 * p + 2 * curve - t);
        s.silk(i, y + layer * (.26 + .64 * crease), .51, hue(h + .3), light * (.19 + .29 * crease));
        const contour = sin(8.8 * p + 4.2 * curve + .8 * t);
        const y2 = center - layer * (1.02 + .38 * curve + .53 * contour);
        s.silk(i, y2, .48 + .5 * rise, hue(h), alpha * (.48 + .2 * fan));
      }
      s.silk(i, center, 6.5 + 1.62 * layer, hue(h + .15), gain * (.12 + .26 * q));
      s.sheet(i, low, v, h + .46, strength * .93);
      s.sheet(i, top, w, h, strength);
      const voice = cos(3.41 * p + b * 1.8 - t);
      const height = center + layer * (.39 * voice + .22 * e + .8 * winding);
      s.silk(i, height, 1.5, hue(h + .86), .46 * gain);
      s.silk(i, height, .45, mix(hue(h + .77), white, .47), .87 * gain);
      const flare = unit(1 - abs(w - v) * .39) * gain * power;
      if (flare > .03) {
        s.silk(i, top + w * .66, 5.6, hue(h + .31), flare * .54);
        s.silk(i, top + w * .66, .68, white, flare * .67);
      }
    }
    const first = ceil(s.width / 2);
    for (let row = 0; row < s.width * s.height; row += s.width) {
      for (let i = first; i < end; i++) s.pixels[row + s.width - 1 - i] = s.pixels[row + i];
    }
    if (!vertical && half > 71) corners(s, live * ease((range - half + 29) / 68), t, tint, rise);
    if (power > .02) {
      const r = 2 + 23.4 * power + .45 * beat + 19.6 * kick;
      s.lens(half, centerLight, r, .83 * t + 2.1 * rise, tint, .56 * rise, live * ease(power / .21));
    }
  }

  function corners(s, a, t, tint, rise) {
    if (a < .005) return;
    for (let end = 0; end < 2; end++) {
      for (let j = -2; j <= 2; j++) {
        let x = end ? s.length - 68 : 68, y = 15;
        for (let i = 1; i <= 28; i++) {
          const f = i / 28;
          const r = 49 + sin(f * PI) * (7 * cos(f * tau + t + j) + j * 4.9 - 13 * rise);
          let nx = 64 - sin(f * tau / 4) * r;
          if (end) nx = s.length - nx;
          const ny = 64 - cos(f * tau / 4) * r;
          const light = a * ease(f * 6) * (j ? ease((1 - f) * 6) : 1);
          const color = hue(tint + j * .16 + .31 * (1 - f));
          if (!j) s.line(x, y, nx, ny, 4, color, .22 * light);
          s.line(x, y, nx, ny, j ? .73 : 1.55, j ? color : mix(color, white, .31), .83 * light);
          x = nx;
          y = ny;
        }
      }
      const pos = 22 + 11 * rise;
      s.lens(end ? s.length - pos : pos, pos, 16 + 5 * rise, t + end, tint + .6, rise * .57, a);
    }
  }

  function shards(s, range, q, t, u, power, tint, kick, show) {
    const bloom = ease((q - .39) * 1.9), count = 1 + floor(range / 6.4);
    const scatter = ease(u / .17) * (1 - ease((u - .32) / .61));
    for (let j = -count; j <= count; j++) {
      const n = rand(j + 743), w = rand(j * 91 + 71);
      const offset = j * 6.4 + (n - .5) * 13;
      const travel = ease((u - n * .13) / (.48 + w * .34));
      const yaw = t * .73 + j * .94, dx = cos(yaw), dy = sin(yaw);
      const glitter = .5 + .5 * sin(j * 17.1 + t * 1.47 + travel * 6.1);
      const a = show * ease((range - abs(offset)) / 29) * (1 - ease((u - .41 - w * .17) / .42)) *
                (.11 + .79 * bloom + .44 * kick) * (.29 + .71 * glitter);
      if (a < .011) continue;
      const x = offset + s.length * .5 + dx * (24 * travel + n * 9);
      const y = 6 + q * (5 + 19 * w) + (.5 + .5 * dy) * (16 + 8 * bloom) * n +
                travel * (15 + 83 * power) * (.22 + .74 * w);
      const size = (.38 + 1.83 * n * n + scatter * (2.7 + 1.24 * w)) * (.61 + .38 * glitter);
      const color = hue(tint + n + .21 * travel);
      if (n > .62 || scatter > .15) {
        const vx = dx * size, vy = dy * size;
        s.light(x, y, 1.9 * size + 1, color, .43 * a);
        s.line(x - vx, y - vy, x + vx, y + vy, .93, color, a);
        if (n > .8) {
          s.line(x + vy * .66, y - vx * .66, x - vy * .66, y + vx * .66, .68, white, a);
          s.light(x, y, .92, white, a);
        } else {
          s.line(x + vx, y + vy, x + .3 * vx - .43 * vy, y + .3 * vy + .43 * vx, .75, white, a);
        }
      } else s.light(x, y, .7 + n, color, a);
    }
  }

  const tracks = [];
  function rim(c, length, depth, edge, q, phase, beat, u, light, show, dpi) {
    if (!diffraction) diffraction = film();
    const vertical = edge % 2;
    const margin = vertical ? min(62, length * .45) : 0;
    length -= margin * 2;
    const scale = min(dpi, 1.4);
    const s = tracks[vertical] || (tracks[vertical] = new Prism());
    // Opposite edges share the charge frame. Each lifts in its own direction.
    const stamp = [length, depth, scale, q, phase, beat, u, light, u > 0 ? edge : vertical].join("/");
    if (s.stamp !== stamp) {
      s.start(length, depth, scale, ease(u / .19));
      const live = show * (1 - ease((u - .18) / .47));
      const t = phase + .95 * u, tint = .694 + .078 * t + .22 * u;
      const power = ease((q - .35) / .65);
      const kick = ease(u / .15) * (1 - ease((u - .16) / .36));
      const rise = power * ease(u / .37), fold = power * ease((u - .035) / .36);
      const half = s.length * .5, range = min(half + 42, 14 + half * ease(q / .86) + 46 * q);
      if (live > .003) sheets(s, range, q, power, beat, kick, rise, fold, t, tint, live, vertical);
      shards(s, range, q, t, u, power, tint, kick, show);
      s.peel(edge, q, phase, u);
      s.finish(light);
      s.stamp = stamp;
    }
    s.show(c, margin, length);
  }
  const caret = {
    shade : "#4917b5", tint : "#3fccff",
    mark(c, x, y, angle, r, a, light) {
      splinter(c, x, y, angle, r * 2.1, r, angle * .19 + .73, a, light);
    }
  };
  Wisp.themes.kaleidoscope = {caret, ink, rim};
})();
