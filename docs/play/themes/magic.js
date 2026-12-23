// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Live Magic preview. Positions and release timing follow Starlight.SilkBand.
(() => {
  "use strict";
  const {abs, ceil, cos, floor, max, min, PI, round, sin, sqrt} = Math;
  const {unit, ease, seed, line, dot, glow, star} = Wisp.ink;

  function glint(c, p, t, power, light) {
    const {x, w, h, salt} = p, y = p.y + h * .32, s = max(.62, h / 22);
    const k = power * (1 - ease((t - .16) / .84));
    const end = x + w * (-.44 + .89 * ease((t + .095) / .39));
    const left = x - .44 * w + .8 * w * ease((t - .24) / .76);
    line(c, left, y, end, y, 3.2 * s, "#5828aa", .55 * k);
    line(c, left, y, end, y, 1.62 * s, light ? "#de7600" : "#ffbf51", .96 * k);
    line(c, left, y, end, y, .67 * s, "#fff7dc", k);
    glow(c, end, y, .49 * h, "#895cfc", .44 * k);
    star(c, end, y, s * (2.15 + 1.5 * sin(3.14 * t)), k, .105 + .94 * t, light);
    for (let j = 0; j < 10; j++) {
      const n = salt + j * 37, a = seed(n), b = seed(n + 1), u = seed(n + 2);
      const f = ease(t * .92 + .08 * u);
      const xx = x + w * (a - .5) * .85 + h * (.46 + .19 * b) * cos(6 * u + f * 2.4) * (1 - f);
      const yy = y - h * ((.26 + .82 * b) * (1 - f) + .085 * sin(7 * u + 4 * f));
      if (j === 1) {
        star(c, xx, yy, s * 1.98, k * .89, .21 + 1.1 * t, light, false);
        continue;
      }
      const d = (.97 + .88 * a) * s * (1 - .37 * f);
      const hue = j % 3 === 0 ? (light ? "#a9520f" : "#ffcb76") :
          j % 2 === 0         ? (light ? "#027d9c" : "#92faff") :
                                (light ? "#6835bd" : "#d6abff");
      dot(c, xx, yy, .86 * d, "#391076", .41 * k);
      dot(c, xx, yy, .56 * d, hue, k);
    }
  }

  function dust(c, p, t, power, light) {
    const {h, w, salt} = p, s = max(.56, h / 22);
    const flash = power * ease((t + .045) / .105) * (1 - ease((t - .04) / .30));
    glow(c, p.x, p.y, h * .68, "#7a37ec", .46 * flash);
    glow(c, p.x, p.y, h * .29, "#ffc668", .57 * flash);
    for (let j = 0; j < 44; j++) {
      const n = (j * 43 + salt) * 13;
      const x = seed(n), y = seed(n + 1), a = seed(n + 2), b = seed(n + 3), z = seed(n + 4);
      const f = (t - .1 * y - .035 * z) / (.6 + .24 * b);
      if (f < 0 || f >= 1) continue;
      const wind = 1 - Math.exp(-3.22 * f), smoke = f * f;
      const op = power * ease((f + .036) / .115) * (1 - ease((f - .08) / .92));
      const turn = a * PI * 2 + (x - .5) * .4;
      const vx = cos(turn) * (.12 + .71 * b), vy = sin(turn) * (.12 + .58 * b);
      const spin = sin(6 * f + 6 * z) * .16;
      const px = p.x + (x - .5) * w * .88 + h * (wind * (vx + spin + .2) + smoke * (.12 + .60 * z));
      const py = p.y + (y - .5) * h * .64 + h * (wind * vy - (.52 + 1.71 * z) * f ** 1.21 + .13 * smoke);
      const color = j % 9 === 0 ? "#fdf6ca" :
          j % 5 === 0           ? (light ? "#007983" : "#75efff") :
          j % 4 === 0           ? (light ? "#ce6704" : "#ffc875") :
          j % 3 === 0           ? "#d39eff" :
                                  "#9971ff";
      const r = s * (.45 + 1.08 * x) * (.96 - .55 * f);
      if (!(j % 13)) {
        star(c, px, py, s * (1.05 + 2.1 * x - .4 * f), op, 1.33 * z + f * .66, light, j % 2 === 0);
      } else {
        const xx = px - r * (1.05 + 2.2 * z) * (vx + .36), yy = py - r * (vy - .75) * (1.65 + 1.55 * b);
        line(c, px, py, xx, yy, r * 2.08, j % 4 === 0 ? "#8e4b22" : "#44168d", op * .49);
        line(c, px, py, xx, yy, r, color, op);
        if (!(j % 2)) dot(c, px, py, r * .45, "#fff5e7", op * .91);
      }
    }
  }

  function ink(c, mark, age, power, _rise, light) {
    (mark.back ? dust : glint)(c, mark, age, power, light);
  }


  const frac = x => x - floor(x);
  const [violet, blue, gold, ice, mauve, pearl, shadow] =
      [0x7a2ef6, 0x667dff, 0xffcc66, 0x65d5ff, 0xc089ff, 0xfff9de, 0x2d136a].map(rgb =>
          Uint32Array.from({length : 256}, (_, a) =>
              a << 24 | floor((rgb >> 16) * a / 255) << 16 |
              floor((rgb >> 8 & 255) * a / 255) << 8 | floor((rgb & 255) * a / 255)));

  // Sample by arc length once so a tight turn has the same brightness as a straight.
  function vein(color, opacity, x0, y0, x1, y1, x2, y2, x3, y3) {
    const at = (a, b, c, d, t) => (1 - t) ** 3 * a + 3 * (1 - t) * t * ((1 - t) * b + t * c) + t ** 3 * d;
    const x = t => at(x0, x1, x2, x3, t), y = t => at(y0, y1, y2, y3, t);
    const arc = [0];
    for (let j = 1; j <= 96; j++) {
      const t = j / 96, prev = (j - 1) / 96;
      arc.push(arc[j - 1] + Math.hypot(x(t) - x(prev), y(t) - y(prev)));
    }
    const count = ceil(2.65 * arc[96]), data = new Float32Array(count * 3);
    for (let i = 0, j = 1; i < count; i++) {
      const f = (i + .5) / count, d = f * arc[96];
      while (arc[j] < d) j++;
      const t = (j - 1 + (d - arc[j - 1]) / (arc[j] - arc[j - 1])) / 96;
      data[i * 3] = x(t);
      data[i * 3 + 1] = y(t);
      data[i * 3 + 2] = sqrt(sin(PI * f)) * (1 - .34 * f);
    }
    return {data, count, color, opacity};
  }
  const plume = [
    vein(gold, .90, 4, 51, 12, 37, 6, 16, 60, 8),
    vein(pearl, .68, 9, 36, 26, 8, 34, 31, 92, 6),
    vein(mauve, .85, 8, 48, 18, 15, 43, 41, 77, 11),
    vein(ice, .55, 4, 25, 4, 9, 23, 5, 51, 4),
    vein(gold, .75, 14, 30, 26, 45, 42, 15, 32, 17),
    vein(pearl, .53, 24, 36, 37, 32, 27, 22, 31, 17),
    vein(gold, .71, 32, 28, 55, 7, 64, 29, 112, 4),
    vein(mauve, .68, 13, 50, 10, 27, 51, 41, 66, 17),
    vein(gold, .67, 2, 19, 11, 2, 26, 12, 34, 3)
  ];
  const tendrils = [
    vein(gold, .96, 15, 17, 49, -1, 68, 27, 117, 6),
    vein(ice, .92, 21, 11, 50, 32, 77, -4, 105, 17),
    vein(mauve, 1, 26, 26, 38, 9, 89, 3, 132, 18),
    vein(pearl, .78, 18, 23, 47, 15, 66, 19, 100, 5),
    vein(gold, .66, 39, 9, 78, -9, 57, 34, 92, 16)
  ];
  const crown = [
    vein(gold, .91, .1, 24, 13, 24, 26, 8, 54, 9),
    vein(mauve, .86, 2, 25, 31, 31, 38, 3, 92, 6),
    vein(pearl, .73, 8, 21, 27, 28, 55, 7, 78, 10),
    vein(gold, .76, 22, 24, 36, 19, 20, 11, 41, 8),
    vein(ice, .54, 12, 23, 32, 37, 49, 6, 106, 7),
    vein(gold, .59, 26, 25, 60, 8, 62, 22, 120, 3),
    vein(pearl, .59, 36, 16, 51, 25, 61, 16, 68, 14)
  ];
  class Silk extends Wisp.Surface {
    constructor() {
      super();
      this.left = new Float64Array(15);
      this.right = new Float64Array(15);
      this.step = new Float64Array(15);
    }

    blend(i, ramp, heat) {
      const a = min(255, heat | 0);
      if (a <= 0) return;
      const base = this.pixels[i], inv = 256 - a;
      this.pixels[i] = ramp[a] + (((base & 0xff00ff) * inv >>> 8 & 0xff00ff) |
                                  (((base >>> 8) & 0xff00ff) * inv & 0xff00ff00));
    }

    thread(x, y, color, strength) {
      if (strength < .9 || y < 0 || y >= this.height - 1) return;
      const p = floor(y), v = y - p, i = x + p * this.width;
      this.blend(i, color, strength * (1 - v));
      this.blend(i + this.width, color, strength * v);
    }

    haze(x, y, r, color, strength) {
      if (strength < .8) return;
      const start = max(0, floor(y) - r), end = min(this.height - 1, floor(y) + r + 1);
      const k = 1 / (r + .65);
      for (let j = start; j <= end; ++j) {
        const v = (j - y) * k, f = 1 - v * v;
        if (f > 0) this.blend(j * this.width + x, color, strength * f * f);
      }
    }

    jewel(x, y, size, color, a) {
      if (a < .01) return;
      const r = ceil(size * 1.45);
      for (let i = max(0, round(x) - r); i <= min(this.width - 1, round(x) + r); i++) {
        const f = max(0, 1 - abs(i - x) / (r + .1));
        this.haze(i, y, r, color, 57 * a * f * f);
        this.thread(i, y, color, 221 * a * f);
        if (f > .72) this.haze(i, y, max(1, floor(r * (f - .7) * 2)), color, 179 * a * f);
        if (f > .87) this.thread(i, y, pearl, 236 * a);
      }
    }

    stamp(x, y, r, ramp, heat) {
      this.light((x + .5) / this.scale, (y + .5) / this.scale, (r - .45) / this.scale, ramp, heat / 255);
    }

    scrolls(pattern, origin, direction, t, alpha, turn = false) {
      const dpi = this.scale, r = .64 + .61 * dpi;
      for (let j = 0; j < pattern.length; j++) {
        const a = alpha * (j < 3 ? 1 : this.peak);
        if (a < .008) continue;
        const {data, count, color, opacity} = pattern[j];
        const sweep = (frac(t * (j % 2 ? .19 : .13) + j * .382) * 1.5 - .25) * count;
        const gain = a * opacity * (.81 + .13 * sin(1.8 * t + j * 2.31));
        for (let i = 0; i < count; ++i) {
          const f = gain * data[i * 3 + 2], d = (i - sweep) / (13 * dpi);
          const k = max(0, 1 - d * d) ** 2;
          const x = origin + direction * data[i * 3 + (turn ? 1 : 0)], y = data[i * 3 + (turn ? 0 : 1)];
          if (x < -4 || x > this.length + 4 || y > this.height / dpi + 4) continue;
          if (j < 2 && !(i % 2)) this.stamp(x * dpi, y * dpi, 3.7 * dpi, shadow, 26 * f);
          this.stamp(x * dpi, y * dpi, r, color, min(231, f * (92 + 89 * k) * dpi));
          if (k > 0) this.stamp(x * dpi, y * dpi, r, pearl, min(230, f * k * 189 * dpi));
        }
        const i = floor(sweep);
        if ((j === 0 || j === 2) && i >= 0 && i + 1 < count) {
          const at = k => data[k] + (sweep - i) * (data[k + 3] - data[k]);
          this.jewel((origin + direction * at(3 * i + (turn ? 1 : 0))) * dpi,
                     at(3 * i + (turn ? 0 : 1)) * dpi, 3.2 * dpi,
                     j ? ice : gold, gain * data[3 * i + 2]);
        }
      }
    }

    lace() {
      const {scale, clock, peak, summit, q, ash, visibility: show, beat} = this;
      const mid = .5 * (this.width - 1), fit = ease((mid / scale - 106) / 120);
      const open = ease((q - .37) / .5) * show * ash, moon = fit * show * ash * summit;
      for (let side = 0; side < 2; side++) {
        const origin = side ? this.width - 1 : 0, dir = side ? -1 : 1;
        const t = clock + side * .93, r = 9 + 5 * this.power + 3.5 * this.lift;
        this.scrolls(plume, origin / scale, dir, t, open);
        this.jewel(origin + dir * r * scale, r * scale, scale * (4.5 + .63 * beat + 1.3 * this.power),
                   gold, show * ash * (.85 + .10 * sin(t * 1.6) + .05 * beat));
        for (let j = 0; j < 9 && open > .01; ++j) {
          const f = j / 9, gain = (.6 + .36 * cos(t * 2 - j * .87)) * peak * open;
          this.jewel(origin + dir * scale * (28 + 45 * f), scale * (33 - 16 * f + 2.5 * sin(PI * f)),
                     (j === 4 ? 2.55 : 1.12) * scale, j % 2 ? pearl : gold, gain);
        }
        this.scrolls(crown, mid / scale, dir, t, moon);
      }
      if (moon < .01) return;
      const y = (12.3 + 1.2 * peak + .38 * sin(clock * 1.5)) * scale;
      const r = (6.15 + 2.5 * peak) * scale;
      this.stamp(mid, y, 16 * scale, shadow, 130 * moon);
      this.stamp(mid, y, 12 * scale, violet, 75 * moon);
      for (let i = round(mid - r - 2); i <= mid + r + 2; ++i) {
        for (let j = max(0, floor(y - r - 1)); j < min(this.height, y + r + 2); ++j) {
          const dx = i - mid, dy = j - y;
          const outside = r + .49 - sqrt(dx * dx + dy * dy);
          const inside = Math.hypot(dx - .23 * r, dy + .34 * r) - r * .935 + .52;
          const a = unit(outside) * unit(inside) * moon;
          this.blend(i + j * this.width, gold, a * 219);
          this.blend(i + j * this.width, pearl, a * 232 * (1 - unit((outside - .38) / scale)));
        }
      }
      const star = .66 + .24 * sin(2.7 * clock);
      this.jewel(mid + .42 * r, y - .4 * r, 3.35 * scale, ice, moon * star);
      this.jewel(mid - .58 * r, y + .78 * r, 4.1 * scale, gold, moon * (1 - star * .56));
      for (let i = 0; i < 5; i++)
        this.jewel(mid, (25.5 + 2.55 * i) * scale, (i === 3 ? 3.6 : 1.18) * scale, i === 3 ? gold : pearl,
                   peak * moon * (.64 + .26 * cos(2 * clock - i * .9)));
    }

    front(x) {
      const f = unit(x / this.half), ripple = .5 - .5 * cos(13 * f + this.edge * 1.81);
      return (.027 + .037 * this.power) * f + .015 * f * (1 - f) * ripple;
    }

    // Position the same knots before, during and after Enter. Their spacing
    // also drives the moving points and the origins of the escaping embers.
    knots(points, x, t, u) {
      const {power, lift, peak, half, edge} = this;
      const f = x / half, seam = ease((half - x) / 67);
      const corner = edge % 2 ? 0 : max(0, 1 - x / 53) * (3 + 5 * power);
      for (let i = 0; i < 3; i++) {
        const wave = sin(x * .018 - 2.2 * t + 2 * i) * .52 + sin(x * .036 + 1.85 * t + i) * .27 +
                     sin(x * .007 + 1.7 * t + i) * .21;
        const span = 2 + power * (4 + i * 2.25) + lift * 1.8 + peak * 2.65;
        points[i + 1] = 2.35 + (1 + wave * seam) * span + corner;
        if (i === 2) points[0] = .74 + .26 * wave * seam;
      }
      if (lift > .001) {
        const env = ease(f * 5) * ease((1 - f) * 5);
        const tide = f * 8.5 - t * 1.65 + .36 * cos(f * 17 + t);
        const spine = 7.5 + env * (7.3 + peak * (9 + 7 * sin(tide) + 3.5 * sin(f * 17 + t * 1.88)));
        const twist = (1.55 + peak * 2.4) * env * sin(5.2 * tide + t * 5.8);
        points[4] = spine;
        points[5] = spine + twist;
        points[6] = spine - twist;
        for (let j = 7; j < 15; j++) {
          const angle = (j - 5) * 2.39996;
          const fan = (4 + peak * 6.5) * sin(f * 11 - t * 1.54 + angle * .341) +
                      (spine - 7) * .36 * sin(f * 17 + t + angle) + 2.6 * cos(27 * f - 1.9 * t + angle);
          points[j] = max(.85, 7 + env * ((spine - 7) * .64 + fan));
        }
      }
      if (u <= 0) return;
      const age = u - this.front(x);
      if (age <= 0) return;
      const w = x * .024 + edge * 1.67 - age * 9;
      const wind = sin(w) * .57 + cos(w * .49 - age * 5.5) * .43;
      const fold = sin(t + x * .043 + age * 8) * ease((half - x) / 65);
      const go = unit((age - .047) * (1 + .19 * wind + .10 * fold) / .515);
      const away = go * (2 - go) * ease(go / .15) * (.36 + .64 * ease(x / 78)) * (.35 + .65 * power);
      const pull = .55 * ease(age / .061) * (1 - ease((age - .052) / .109));
      const target = 2 + points[lift > .001 ? 4 : 1] * .6;
      const kindling = .53 + .23 * wind + .09 * fold;
      const flutter = sin(x * .064 + age * 13 + t) * ease((half - x) / 65);
      const braid = .24 * sin(t + x * .038 + age * 10) * ease((half - x) / 65);
      for (let j = 1; j < this.count; j++) {
        const height = points[j] + (target - points[j]) * pull;
        const eddy = cos(x * .021 - age * 7.5 + edge * .8 + 2.39996 * j);
        const distance = j === 1 ? kindling :
                         j === 2 ? .28 + .13 * eddy + .045 * flutter :
                         j === 3 ? .19 + .11 * wind + .04 * flutter :
                         j < 7   ? kindling * .88 + (j === 4 ? .035 : j === 5 ? braid : -braid) :
                                   .38 + .23 * eddy + .14 * wind + .03 * flutter;
        points[j] = height + max(0, this.room - height) * away * max(.02, distance);
      }
    }

    sparks(side) {
      const {u, power, edge, extent, scale, bright, right} = this;
      if (u < .052 || bright < .008) return;
      const count = floor(min(260, extent * (.068 + .194 * power))) + 3;
      const origin = side ? this.width - 1 : 0, step = side ? -scale : scale;
      for (let i = 0; i < count; i++) {
        const s = i + .439 * edge + .339 * side;
        const p = frac(s * .61803399 + .284), v = frac(s * .754877667 + .6), w = frac(s * .56984029 + .37);
        const d = (i + p) * extent / count;
        const begin = this.front(d) + .055 + .125 * v * v;
        const t = (u - begin) / (.34 + .42 * p);
        if (t <= 0 || t >= 1) continue;
        const a = bright * ease(t / .065) * (1 - ease((t - .08) / .9)) * (.4 + .6 * w) *
                  (1 - ease((u - .64) / .30)) * ease((extent - d) / 24) * (edge % 2 ? ease(d / 42) : 1);
        if (a < .01) continue;
        const phase = this.born + .93 * side + begin * (.98 + power * .68) * (1 - .54 * begin);
        this.knots(right, d, phase, begin);
        const strand = this.lift > .55 && i % 4 === 1 ? 5 : power > .32 && !(i % 3) ? 2 : 1;
        const y = right[strand], draft = sin(d * .023 + 1.5 * edge);
        const travel = (.16 + .69 * v + .12 * draft) * (.38 + .62 * power) * max(0, this.room - y);
        const slide = (p - .44 + .27 * draft) * (13 + 53 * power);
        const curve = (w - .5 + .5 * draft) * (6 + 21 * power), z = t * (2 - t);
        const size = (i % 11 ? .81 + 1.04 * p : 2.5 + 1.5 * w) * scale * (1 - .39 * t);
        const color = !(i % 7) ? pearl : !(i % 4) ? gold : strand === 2 ? ice : i % 3 === 1 ? mauve : blue;
        if (!(i % 3) && t < .65) {
          for (let j = 1; j <= 8; j++) {
            const f = max(0, t - j * .009 * (.59 + p)), h = f * (2 - f);
            const x = origin + step * (d + slide * h + curve * h * (1 - h) * 4);
            this.stamp(x, scale * (y + travel * h), 1.24 * scale, color, (9 - j) * 11 * a);
          }
        }
        const x = origin + step * (d + slide * z + curve * z * (1 - z) * 4);
        this.jewel(x, scale * (y + travel * z), size, color, a);
      }
    }

    beads(side, t) {
      const {u, q, scale, bright, right, ash, extent, power, peak, lift} = this;
      const start = side ? this.width - 1 : 0, step = side ? -scale : scale;
      for (let i = 0; i < 9 && ash > .001; ++i) {
        const f = i < 3 ? frac(t * .31 + i * .34) : frac(t * .093 + (i - 3) / 6);
        const x = f * extent;
        this.knots(right, x, t, u);
        if (i < 3) {
          const a = ash * bright * (i === 0 ? 1 : i === 1 ? this.rise : this.summit) * sin(f * PI);
          this.jewel(start + step * x, right[i + 1] * scale, (4.1 + 2.2 * power) * scale,
                     i === 0 ? gold : i === 1 ? ice : mauve, a);
        } else {
          const j = i - 3;
          const a = ash * peak * bright * ease(x / 62) * ease((extent - x) / 62) * (.58 + .31 * sin(t * 2.3 + j));
          this.jewel(start + step * x, right[5 + j % 2] * scale, (1.9 + 1.35 * sin(f * PI)) * scale,
                     j % 2 ? gold : pearl, a);
        }
        if (i === 2 && peak <= .001) break;
      }
      for (let j = 0; j < 47; j++) {
        const amount = unit(2 + power * 26 + 19 * lift - j);
        if (!amount) break;
        const seed = j * .61803399 + .131 * side + .185 * this.edge;
        const x = extent * frac(seed + .041 * sin(j * 2.7 + t * .61));
        const age = frac(t * (.33 + .29 * frac(j * .44)) + .24 + seed * 3.6);
        const height = 11 + 12 * frac(seed * 4.73) + 24 * lift * (.48 + .52 * sin(3 * seed));
        const y = 3 + (3 + q * height) * age;
        const alpha = this.last * amount * this.visibility * (.72 + .24 * sin(t + seed)) * sin(PI * age) * ease((extent - x) / 17);
        const size = j % 5 ? .64 + 1.34 * frac(seed * 1.41) : 2.1 + (1.6 + peak * 1.85) * sin(age * 3);
        const color = !(j % 4) ? gold : !(j % 3) ? ice : j % 2 ? blue : mauve;
        this.jewel(start + step * x, y * scale, size * scale, color, alpha);
      }
    }

    braid(side, t) {
      const {left, right, step, scale, extent, power, peak, bright, u, lift, count} = this;
      const m = min(floor((this.width + 1) / 2), ceil(extent * scale));
      const end = min(m, floor((this.width + 1 - side) / 2));
      const spacing = max(3, floor(scale * (peak > .001 ? 4.4 : 6.5)));
      const crestWidth = lift * ease(u / .105) * (1 - ease((u - .13) / .21));
      const join = (.465 - .93 * side) * ease(u / .068);
      const spread = ceil((2.72 + lift * 1.36) * scale);
      const glow = max(4, floor((4.5 + 9.75 * power + 4.6 * crestWidth) * scale));
      const depth = min(this.height, floor(scale * (7 + power * 16 + lift * 12 + peak * 14)));
      const horizontal = !(this.edge % 2), meeting = ease((this.q - .675) / .07);
      this.knots(right, 0, t, u);
      for (let p = 0; p < end; p += spacing) {
        left.set(right);
        const d = (p + .5 * spacing) / scale;
        this.knots(right, (p + spacing) / scale, t, u);
        for (let j = 0; j < count; j++) step[j] = (right[j] - left[j]) / spacing;
        const taper = max(meeting, ease((extent - d) / 55));
        const entrance = horizontal ? .57 + .43 * ease(d / 68) : ease(d / 46);
        const lightTime = join ? t + join * (1 - ease((this.half - d) / 65)) : t;
        const surface = bright * taper * entrance, moving = cos(lightTime * 2 + d * .027);
        let gain = surface * (.91 + .09 * moving), heat = surface * (.93 + .07 * moving) * (145 + 28 * lift);
        let shine = 0, crest = 0, echo = 0;
        if (u > 0) {
          const age = u - this.front(d);
          const hue = .5 + .5 * cos(lightTime * 1.8 - d * .032 + age * 7.7);
          const punch = gain * (.19 + .81 * power);
          shine = punch * ease(age / .058) * (1 - ease((age - .115) / .128));
          crest = shine * (.25 + .75 * hue * hue) * power * ease(age / .10);
          echo = punch * (.64 + .36 * hue) * ease((age - .069) / .1) * (1 - ease((age - .19) / .39));
          gain *= (1 - ease((age - .139 - .066 * hue) / .486)) * this.last;
          heat *= 1 - ease((age - .044) / .29);
        }
        const water = this.rise * max(ease((extent * (.64 + .36 * power) - d) / 61), ease((this.q - .96) / .04));
        const heather = this.summit * ease((extent * .94 - d) / 62);
        const deep = lift * ease(d / 53) * ease((extent - d) / 53) * gain;
        const ridge = peak > .001 ? .5 + .5 * sin(.039 * d - 2.9 * t) : 0;
        const gleam = peak * deep * ridge ** 5;
        const sky = max(1, min(this.height, floor(depth * (.77 + .14 * left[0]))));
        for (let i = p; i < min(end, p + spacing); i++) {
          const x = side ? this.width - 1 - i : i;
          if (heat > .1) {
            const lip = horizontal ? 1 : ease(i / (scale * 44));
            const peakAtEdge = heat * lip * (taper < .99 ? ease((extent - i / scale) / 45) : 1);
            for (let j = 0; j < sky; j++) this.blend(x + j * this.width, shadow, peakAtEdge * (1 - j / sky) ** 2);
          }
          const rib = left[1] * scale;
          this.haze(x, rib, spread + 2, violet, 76 * gain);
          this.thread(x, rib, violet, 208 * gain);
          this.thread(x, rib + .81, blue, 130 * gain);
          if (shine + echo > .001) {
            this.haze(x, rib, glow * 2, violet, 121 * shine + 26 * echo);
            this.haze(x, rib, glow, mauve, 161 * shine + 35 * echo);
            this.haze(x, rib, spread + 1, ice, 166 * shine + 46 * echo);
            this.haze(x, left[3] * scale, glow, violet, 81 * shine);
            this.haze(x, rib + glow * .58, glow * 2, blue, 123 * shine);
            this.haze(x, rib + glow * .74, glow, gold, 89 * crest);
            this.thread(x, rib, gold, 225 * shine + 26 * echo);
            this.thread(x, rib + .61 * scale, pearl, 206 * shine + 48 * echo);
            this.haze(x, left[2] * scale, glow, blue, 127 * shine + 34 * echo);
            this.thread(x, left[2] * scale, pearl, 165 * shine + 51 * echo);
            if (deep > .001) {
              this.haze(x, left[6] * scale, glow, gold, (69 * shine + 11 * echo) * ridge);
              this.thread(x, left[6] * scale, pearl, (187 * shine + 65 * echo) * ridge);
              this.haze(x, left[4] * scale, spread + 2, violet, 118 * shine + 25 * echo);
            }
          }
          if (water > .001) {
            this.haze(x, left[2] * scale, spread, ice, 50 * water * gain);
            this.thread(x, left[2] * scale, ice, 229 * water * gain);
          }
          if (heather > .001) {
            this.haze(x, left[3] * scale, spread, mauve, 46 * heather * gain);
            this.thread(x, left[3] * scale, mauve, 182 * heather * gain);
          }
          if (deep > .001) {
            const center = left[4] * scale;
            this.haze(x, center, spread + 3, violet, 54 * deep);
            this.thread(x, center, blue, 181 * deep);
            this.thread(x, center + .73, pearl, 77 * deep + 67 * gleam);
            this.thread(x, left[5] * scale, mauve, 106 * deep + 33 * gleam);
            this.thread(x, left[6] * scale, gold, 54 * deep + 113 * gleam);
            for (let j = 7; j < count; j++) {
              const color = !(j % 3) ? mauve : j % 3 === 1 ? blue : ice;
              this.thread(x, left[j] * scale, color, (j % 2 ? 37 : 55) * deep);
            }
          }
          if (shine > .001) {
            this.haze(x, rib, spread + 1, pearl, 127 * shine);
            this.thread(x, rib, pearl, 239 * shine);
            this.thread(x, rib + 1.21 * scale, gold, 208 * crest);
            this.thread(x, left[2] * scale, ice, 216 * shine);
            if (deep > .001) {
              this.haze(x, left[5] * scale, glow, mauve, 118 * shine);
              this.thread(x, left[6] * scale, pearl, 153 * crest);
            }
          }
          for (let j = 0; j < count; j++) left[j] += step[j];
        }
      }
    }

    render(edge, q, phase, beat, u, light, margin) {
      this.q = q;
      this.u = u;
      this.edge = edge;
      this.beat = beat;
      this.half = .5 * this.length;
      this.room = this.height / this.scale - 3;
      this.power = ease((q - .04) / .94);
      this.visibility = ease(q / .082) * (edge % 2 ? ease((q - .16) / .36) : 1);
      this.bright = this.visibility * (.49 + .51 * q) * (.95 + .05 * beat);
      this.summit = ease((q - .51) / .31);
      this.rise = ease((q - .12) / .39);
      this.lift = ease((q - .62) / .29);
      this.peak = ease((q - .825) / .175);
      this.count = this.lift > .001 ? 15 : 4;
      this.born = phase + edge * 1.62;
      this.clock = this.born + u * (.98 + this.power * .68) * (1 - .54 * u);
      this.ash = 1 - ease((u - .063) / .23);
      this.last = 1 - ease((u - .141) / .621);
      this.extent = min(this.half, 96) + max(0, this.half - 96) * ease((q - .045) / .63);
      for (let side = 0; side < 2; side++) {
        const t = this.clock + .93 * side;
        if (this.last > .001) {
          this.braid(side, t);
          this.beads(side, t);
        }
        this.sparks(side);
      }
      if (!(edge % 2) && this.ash > .001) this.lace();
      const joined = this.visibility * this.ash * ease((q - .56) / .31);
      if (joined > .006) {
        // Carry each horizontal corner's clock into the adjoining side.
        const across = !(edge % 2);
        for (let end = 0; end < 2; end++) {
          const source = across ? edge : (edge + (end ? 1 : 3)) % 4;
          const t = this.clock + (source - edge) * 1.62 + (across ? end : 1 - end) * .93;
          const x = end ? (this.width - 1) / this.scale + margin : -margin;
          this.scrolls(tendrils, x, end ? -1 : 1, t, joined, across);
        }
      }
      this.peel(edge, q, this.born, u);
      this.finish(light);
    }
  }

  const surfaces = [];
  function rim(c, length, depth, edge, q, phase, beat, u, light, show, dpi) {
    const margin = edge % 2 ? min(62, length / 4) : 0;
    const index = edge % 2;
    const surface = surfaces[index] || (surfaces[index] = new Silk());
    length -= margin * 2;
    surface.start(length, depth, min(dpi, 1.4), u > 0 ? ease((q - .35) / .65) : 0);
    surface.render(edge, q, phase, beat, u, light, margin);
    surface.show(c, margin, length);
  }
  const caret = {
    shade : "#5828aa", tint : "#ae7aff",
    mark(c, x, y, angle, r, a, light) {
      star(c, x, y, r * 1.74, a, angle * .17, light);
    }
  };
  Wisp.themes.magic = {caret, ink, rim};
})();
