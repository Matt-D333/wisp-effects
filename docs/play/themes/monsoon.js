// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Water on glass. The small letters and the deep tide share one sky.
(() => {
  "use strict";
  const {abs, min, max, floor, round, sin, cos, PI} = Math;
  const {ease, unit, rand, dot, line} = Wisp.ink;
  const tau = 2 * PI;

  function mix(back, front, value) {
    const t = floor(unit(value) * 256), s = 256 - t;
    return (((back & 0xff00ff) * s + (front & 0xff00ff) * t) >>> 8 & 0xff00ff) |
           (((back & 0x00ff00) * s + (front & 0x00ff00) * t) >>> 8 & 0x00ff00);
  }

  const glass = new Uint32Array(512);
  const sky = [0x0b1930, 0x102853, 0x124b82, 0x276aca, 0x268bdb, 0x16baca, 0x55e9ef, 0x96f5f8, 0xedffff];
  for (let i = 0; i < glass.length; i++) {
    const band = i >> 6;
    glass[i] = mix(sky[band], sky[band + 1], (i % 64) / 64);
  }
  const refract = shine => glass[floor(511 * unit(shine))];

  // A stretched neck above a round foot. Bend the reflection of the
  // horizon across the surface, then add two smaller specular lights.
  function lens(s, x, y, r, neck, lean, phase, a) {
    if (r < .12 || a < .005) return;
    if (r * s.scale < 2.7) {
      bead(s, x, y, r, a);
      return;
    }
    const size = r * s.scale, back = 1 / size;
    const cx = x * s.scale - .5, cy = y * s.scale - .5;
    const drift = .13 * sin(phase);
    const top = max(0, floor(cy - size * (1 + neck) - 1));
    const end = min(s.height - 1, floor(cy + size + 1));
    for (let j = top; j <= end; j++) {
      let v = (j - cy) * back;
      if (v < 0)
        v /= 1 + neck;
      const rise = max(0, -v);
      const bend = cx + size * (lean * rise * rise + .035 * v * (1 - v * v));
      const narrowing = 1 - .91 * unit(neck) * rise * rise;
      const inv = back / narrowing;
      const left = max(0, floor(bend - size * narrowing - 1));
      const right = min(s.width - 1, floor(bend + size * narrowing + 1));
      let dest = j * s.width + left;
      for (let i = left; i <= right; i++, dest++) {
        const u = (i - bend) * inv;
        const d = 1 - v * v - u * u;
        const cover = unit(.52 + d * size * .5 * narrowing);
        if (cover < .004) continue;
        const z = Math.sqrt(max(0, d));
        const bank = v + .22 * u * u + .16 * u + drift;
        const flash = unit(1 - 12 * abs(bank - .45 + .2 * z));
        const horizon = ease((bank + .21) * 3.6);
        const rim = unit(1 - 4.7 * abs(z - .45));
        const glow = .21 + .34 * horizon - .13 * u + .17 * v + .14 * flash;
        const line = unit(1 - 6.4 * abs(z - .72 - u * .12));
        const k = .42 * rim + .5 * line * max(0, v - u * .41);
        let tone = refract(glow + k);
        if (z < .29)
          tone = mix(0x124b82, tone, z * 3.44);
        const reflected = unit(1 - 12 * abs(z + .22 * u - .49)) * unit(-1.6 * v - .08);
        if (reflected > 0)
          tone = mix(tone, 0xedffff, reflected);
        const fog = .95 - .53 * z * z + .3 * flash + .43 * k;
        s.blend(dest, tone, 255 * cover * a * unit(fog));
      }
    }
    s.light(x - r * .39, y - r * .48, .36 * r, 0x96f5f8, .6 * a);
    s.light(x - r * .37, y - r * .52, .19 * r + .35, 0xedffff, a);
    s.light(x + .42 * r, y + .57 * r, r * .23, 0xedffff, .91 * a);
    if (r >= 3) {
      s.light(x - r * .17, y - r * .62, .074 * r, 0xedffff, .93 * a);
      s.light(x + r * .6, y - r * .31, .107 * r, 0xffd9a0, .89 * a);
      s.light(x - r * .01, y + r * .72, .089 * r, 0xedffff, .88 * a);
    }
  }

  function bead(s, x, y, r, a) {
    if (r <= .08 || a <= .006) return;
    s.light(x, y + r * .23, 1.26 * r, 0x124b82, .91 * a);
    s.light(x, y, 1.06 * r, 0x55e9ef, a);
    s.light(x - .19 * r, y - .22 * r, .69 * r, 0xedffff, a);
  }

  function gleam(s, x, y, span, a, tint = 0x96f5f8) {
    if (a < .008 || span <= .1) return;
    s.light(x, y, 1.2 * span, tint, .28 * a);
    s.light(x, y, .34 * span, tint, .85 * a);
    s.line(x - span, y, x + span, y, .44, 0xedffff, .56 * a);
    s.line(x, y - span * .47, x, y + span * .47, .56, 0xedffff, .61 * a);
    s.light(x, y, .16 * span + .48, 0xedffff, a);
  }

  function pool(s, x, y, radius, tilt, phase, a, weight = 1) {
    if (radius <= .35 || a < .006) return;
    const b = tilt * radius;
    const n = radius > 14 ? 34 : 19;
    for (let side = -1; side <= 1; side += 2) {
      let px = x - radius, py = y;
      for (let j = 1; j <= n; j++) {
        const t = j * PI / n, arc = sin(t);
        const angle = t * 6 + phase + side * .8;
        const shine = .5 + .5 * cos(angle + 1.46 * sin(2.52 * t + phase));
        const xx = x - radius * cos(t);
        const yy = y + side * b * arc * (1 + .043 * sin(2.4 * angle) + .054 * cos(t));
        const k = a * (.29 + .71 * shine);
        s.line(px, py + .28, xx, yy + .28, 1.47 * weight, 0x124b82, .81 * k);
        s.line(px, py, xx, yy, .76 * weight, side < 0 ? 0x55e9ef : 0xc5fbff, k);
        if (shine > .56) {
          const lift = side * arc * (1.06 + .4 * sin(phase + t));
          s.line(px, py - lift, xx, yy - lift, .49 * weight, 0x96f5f8, (shine - .56) * a);
        }
        px = xx;
        py = yy;
      }
    }
  }

  function sprayFan(s, x, y, span, height, u, seed, count, a, wind = 0) {
    if (a < .01 || u <= 0 || u >= 1) return;
    for (let i = 0; i < count; i++) {
      const id = seed + i * 31;
      const f = rand(id + 1), depth = rand(id + 2);
      const t = unit((u - .12 * rand(id + 7)) * (1.01 + rand(id + 3) * .3));
      if (t <= 0 || t >= 1) continue;
      const side = (i & 1) === 0 ? -1 : 1;
      const vx = span * (side * (.2 + .94 * f) + wind);
      const vy = height * (.28 + .78 * depth);
      const px = x + t * vx, py = y - 4 * vy * t * (1 - t) + span * .22 * (f - .5) * t;
      const fade = a * ease(t * 13) * (1 - ease((t - .53) * 2.17));
      const r = (.46 + 1.13 * rand(id + 4)) * (.65 + .35 * depth);
      const trail = .019 + .073 * depth;
      s.line(px, py + .23, px - vx * trail, py + vy * (1 - 2 * t) * 4 * trail,
         .85 * r, 0x268bdb, .45 * fade);
      s.line(px, py, px - vx * trail * .61, py + vy * (1 - 2 * t) * 2.44 * trail,
         .48 * r, 0x96f5f8, .94 * fade);
      if (i % 9 === 1)
        s.light(px, py, 2.27 * r, 0x22cfca, .39 * fade);
      bead(s, px, py, r, fade);
    }
  }

  function crown(s, x, y, size, t, seed, a) {
    const begin = ease(t / .26), close = ease((t - .29) / .48);
    const lift = size * begin * (1 - close);
    const width = size * (.19 + 1.09 * Math.sqrt(t));
    const show = a * (1 - ease((t - .4) / .42));
    if (lift < .1 || show < .01) return;
    const fingers = 7 + seed % 3, steps = fingers * 7;
    let lastX = x, lastY = y, footX = x;
    for (let i = 0; i <= steps; i++) {
      const turn = tau * i / steps;
      const z = -sin(turn), side = cos(turn);
      const face = .56 + .31 * z;
      const roll = turn * fingers + .32 * sin(turn * 3 + seed);
      const peak = .5 + .5 * cos(roll);
      const fin = peak * peak * peak;
      const ridge = (.58 + .42 * fin) * (.79 + .19 * cos(3 * turn + seed));
      const lip = width * (1.12 + .13 * ridge);
      const sx = x + lip * side, sy = y + z * .26 * lip;
      const px = sx + side * .13 * lift, py = sy - lift * ridge;
      const baseX = x + .64 * width * side, baseY = y + z * width * .14;
      const alpha = show * (1 - .34 * z);
      const seam = (2.5 + .76 * (1 - peak)) * size / 16;
      if (i > 0) {
        s.line(baseX, baseY, px, py, seam, 0x124b82, .24 * alpha);
        s.line(baseX, baseY, px, py, seam * .59, 0x22cfca, (.1 + .21 * peak) * alpha);
        s.line(lastX, lastY + .22, px, py + .22, 1.49, 0x124b82, alpha);
        s.line(lastX, lastY, px, py, .76, refract(.67 + .32 * peak), alpha);
        s.line(footX, baseY, baseX, baseY, .76, 0x55e9ef, .74 * face * show);
      }
      if (i % 7 === 0 && i < steps) {
        const tx = px + side * lift * .16, ty = py - lift * .15;
        s.line(baseX, baseY, tx, ty, .71, 0xedffff, .81 * show);
        lens(s, tx, ty, .51 + size * .038, .17, .1, turn, show);
      }
      lastX = px;
      lastY = py;
      footX = baseX;
    }
  }

  function land(s, x, y, seed, u, a) {
    // A sliding highlight uncurls from the same side as the drop.
    // The first flash stays on the baseline, clear of the letter.
    const side = rand(seed + 2) > .5 ? 1 : -1;
    const flight = unit((u + .047) / .371);
    const rise = 1 - flight * flight;
    const start = a * (1 - ease((u - .26) / .18));
    const swing = 4.31 + rand(seed + 9) * 2.87;
    const px = x + side * rise * swing, py = y - rise * (16 + rand(seed + 8) * 5);
    s.light(x, y, 5, 0x22cfca, .31 * start);
    s.line(x - 2.1 * flight, y, x + 2.1 * flight, y, .68, 0xedffff, .75 * start * flight);
    if (start > .01) {
      const length = 3 + 6 * flight;
      const dx = side * (1.1 + 1.7 * flight);
      s.line(px, py, px + dx, py - length, .91, 0x124b82, .68 * start);
      s.line(px, py, px + dx * .58, py - length * .58, .59, 0x96f5f8, start);
      s.light(px, py, 5.12, 0x268bdb, .34 * start);
      lens(s, px, py, 1.95 + .22 * flight, .59 + .57 * flight, side * .58, u * 4, start);
      bead(s, px + dx, py - length + 1, .84, .81 * start);
    }
    const t = unit((u - .291) / .709);
    const hit = a * ease(t * 7.2) * (1 - ease((t - .22) / .78));
    if (hit <= .003) return;
    const ring = 2 + 10.41 * Math.sqrt(t);
    pool(s, x, y, ring, .27, 5 * t + seed, hit, 1.15);
    pool(s, x, y, ring * .62, .25, 6 * t, .72 * hit);
    crown(s, x, y, 4.94, t, seed % 7, .72 * hit);
    const streak = side * 9 * Math.sqrt(t);
    gleam(s, x - streak, y - 31 * t * (1 - t), 2.65, .89 * hit, 0xffd9a0);
    gleam(s, x + side * 1.24, y - .62, 6.28, (1 - t) * hit, rand(seed + 8) < .23 ? 0xffd9a0 : 0x96f5f8);
    sprayFan(s, x, y, 13.72, 10.9, t, seed, 14, hit, -.17 * side);
  }

  function rise(s, x, y, w, seed, u, a) {
    const show = a * (1 - ease((u - .38) / .62));
    const kick = 1 - ease(u / .55);
    pool(s, x, y + 7.72, 2 + kick * 10, .25, seed - u * 6, show * kick);
    gleam(s, x, y + 1 - 12 * u, 7, .67 * show * kick);
    // Fine spray first fills the old cell. Then two curls lift it
    // into the air, with the smallest flecks carried furthest.
    const count = 26;
    for (let i = 0; i < count; i++) {
      const id = seed + 71 * i;
      const depth = rand(id + 1), speed = rand(id + 2);
      const t = unit((u - .13 * rand(id + 3)) / .87);
      const swirl = 1 - Math.pow(1 - t, 2);
      const side = (i & 1) === 0 ? 1 : -1;
      const size = (.74 + 1.46 * depth) * (1 - .68 * t);
      const curl = sin(6 * t + depth * 5 + seed) * 4.4 * swirl;
      const dx = side * (.46 * w * depth + (3 + speed * 14) * swirl) + curl;
      const start = (rand(id + 4) - .5) * 14;
      const lift = (27 + 15 * speed - 6 * depth) * t * (.52 + .48 * t);
      const px = x + dx, py = y + start - lift;
      const weight = show * (.62 + .38 * rand(id + 6));
      if (i % 4 !== 0) {
        const tail = t * (4 + 9 * speed);
        const offset = (side * 6 + curl * 1.71) * t * (1 - t);
        s.line(px, py, px - offset, py + tail, .89 * size, 0x124b82, .62 * weight);
        s.line(px, py, px - offset * .63, py + tail * .63, .57 * size, 0x22cfca, .89 * weight);
      }
      if (i % 3 === 0) {
        s.light(px, py, 2.9 * size, 0x268bdb, .31 * weight);
        lens(s, px, py, size, .15, -.14 * side, u + i, weight);
      } else
        bead(s, px, py, size * .73, weight);
      if (i % 7 === 3) {
        const flash = ease(1 - abs(t - .52 * speed) / .26);
        gleam(s, px, py, 2.61, .82 * flash * weight, i === 10 ? 0xffd9a0 : 0xc5fbff);
      }
    }
  }

  function droplet(s, x, y, w, seed, writing, u, amount) {
    const cx = x + (rand(seed) - .5) * .28 * w;
    if (writing) land(s, cx, y + 7.71, seed, u, amount);
    else rise(s, cx, y, w, seed, u, amount);
  }

  function cubic(a, b, c, d, t) {
    const v = 1 - t;
    return v * v * (v * a + 3 * t * b) + t * t * (3 * v * c + t * d);
  }

  // A single tide profile anchors each drop, wave and glint to the same
  // moving surface. Horizontal bands include the two turning corners.
  function shore(c, length, room, edge, q, phase, beat, u, _day, show) {
    const light = show * (1 - ease((u - .29) / .68));
    if (light < .003) return;
    const vertical = edge % 2 === 1;
    // The horizontal surface rounds up to a complete row. Share one
    // pixel boundary with the side strips even at fractional zoom.
    const transform = c.getTransform();
    const pixels = vertical ? Math.hypot(transform.a, transform.b) : Math.hypot(transform.c, transform.d);
    const join = floor(min(room, 62) * pixels + 1e-6) / pixels;
    if (vertical) {
      if (length <= join * 2) return;
      c.translate(join, 0);
      length -= join * 2;
    }
    const b = Wisp.strip(c, length, room, edge, u);
    const rimDepth = min(b.depth, Math.ceil(62 * b.scale) / b.scale);
    const time = phase + edge * 1.37 + u * 2.34;
    const half = length * .5;
    const reach = min(85, half) + max(85, half) * ease(q / .80);
    const size = min(1, rimDepth / 42);
    const power = light * (.46 + .54 * q);
    const burst = ease(u / .09) * (1 - ease((u - .13) / .34));
    const surge = ease(u / .39);
    // Both strips ease into the same turning crest as the tide lifts.
    const bendRadius = min(42 + 16 * surge, rimDepth * (.78 + .16 * surge));
    const close = ease((reach - half) / 62) * ease((q - .57) / .22);
    const turn = vertical ? 0 : bendRadius * close;
    const extra = ease((b.depth - rimDepth) / 15);
    const curl = close * (1 - ease((u - .05 - extra * .17) / (.15 + extra * .28)));
    const wash = ease((u - .18) / .65);
    const wind = sin(time * .79 + edge * .8);
    const weight = size;
    const swell = (1.54 + 9.8 * q + 1.45 * beat) * weight;

    function strength(x) {
      const d = min(x, length - x);
      const visible = ease((d + reach - half) / 61);
      const fade = ease((d - turn) / (34 + 48 * surge));
      return visible * (fade + (1 - fade) * curl);
    }

    // Two reusable cross-sections allow sampling the slope beside a drop
    // without changing the position that the rain and foam just sampled.
    const here = {}, beside = {};
    function sample(x, section = here) {
      const d = min(x, length - x);
      const coast = close * (1 - ease((d - turn) / (38 + 48 * surge)));
      const t = time, drift = x - 23 * t;
      const longWave = sin(.032 * drift - .77 * t + .54 * sin(.017 * x + .81 * t));
      const shortWave = sin(.076 * x + t * 2.17 + longWave * .91);
      const fold = sin(.119 * drift - shortWave * 1.24);
      const swellHeight = .58 * longWave + .29 * shortWave + .13 * fold;
      const fringe = sin(.28 * drift + 1.24 * shortWave + .61 * fold + 2.1 * t);
      let surface = (4 + 11.5 * q) * size +
              swell * (swellHeight + .31 * swellHeight * swellHeight + .036 * fringe);
      const glint = .5 + .5 * sin(.037 * x + 2.83 * t + shortWave - .53 * longWave);
      const strength = .53 + .32 * fold + .15 * shortWave;
      surface += (15.4 * size - surface) * coast;
      const water = (.64 + .39 * glint + .09 * fold) * (1 - coast) + coast;
      let crest = surface + 3 * weight * burst;
      const peel = ease(u / .115) * (3 + 3 * q) * size;
      // Leave space above the lip for the smallest beads and
      // specular rays even when the band cannot grow on Enter.
      const clearance = min(9.6, b.depth * .35);
      const space = max(0, b.depth - crest - peel - clearance);
      const ride = surge === 0 ? 0 : .53 + .165 * swellHeight + .051 * shortWave +
             .125 * sin(.0122 * drift - .88 * t + .31 * longWave);
      let lift = space * surge * (.44 + .56 * q) * ride * (1 + .09 * wash);
      if (coast > 0 && surge > 0) {
        const rise = max(0, bendRadius * .68 - crest - peel) * surge;
        lift += (rise - lift) * coast;
      }
      // A tight roll shoots out ahead of the sheet, which then
      // thins to a broken silver line. No time step depends on q.
      let width = surface * (.8 + .14 * water) * (1 - .58 * wash);
      width += 3.3 * burst * water + .15 * lift * (1 - wash);
      crest = min(b.depth - clearance, crest + peel + lift);
      const floor = max(.28 * peel, crest - width);
      const salt = .5 + .5 * sin(.218 * drift + .79 * fold + 1.37 * t + .27 * fringe);
      section.crest = crest;
      section.floor = floor;
      section.shine = glint * (1 - coast) + .59 * coast;
      section.flux = strength * (1 - coast) + .38 * coast;
      section.salt = salt * (1 - coast) + .57 * coast;
      section.veil = wash > 0 ? .55 + .45 * (1 - coast) * sin(x * .019 - time * 2.4 + 1.8 * fold) : 1;
      return section;
    }

    function water(dest, start, step, count, jump, s, alpha) {
      const width = max(1, s.crest - s.floor);
      const inv = 1 / width, edge = .75 + .19 * s.flux;
      const focus = .14 + .54 * s.flux + .07 * s.salt;
      const glint = .91 * s.shine * s.shine + .35 * burst;
      const intensity = .76 + .18 * s.shine + .18 * q;
      const visible = alpha * 255 * (1 - wash * (.65 + .45 * s.veil));
      const line = 1.04 / (1 + .55 * burst);
      const band = .43 + .21 * s.salt - .27 * s.shine;
      const first = s.crest - start;
      for (let i = 0; i < count; i++, dest += jump) {
        const h = first - i * step;
        const v = h * inv;
        if (v > 1.06 || h < -3.5) continue;
        const rim = unit(1 - abs(h - .31) * line);
        const veil = unit(1 - abs(h - 1.4) * .38);
        const ripple = unit(1 - abs(v - focus) * width * .79);
        const lace = unit(1 - abs(v - band) * 6.74);
        const baseLight = unit(1 - abs(v - .77) * 4);
        const air = unit(1 - abs(h + .8) * .36);
        let a = (.095 + .21 * s.shine + .08 * burst) * unit(1 - v * .72);
        a += .175 * baseLight + .36 * lace + .3 * ripple * (.4 + s.flux);
        a += .31 * rim + .35 * veil * edge;
        if (h < 0)
          a = .32 * air * air + .4 * rim;
        const ink = visible * unit(a) * unit(6 - 5.75 * v);
        if (ink < 1) continue;
        let k = .095 + .14 * s.flux + (.29 + glint * .22) * veil;
        k += .21 * lace * (.81 + s.salt) + .41 * ripple * (1.22 - s.flux) + .17 * baseLight;
        k += rim * (.31 + .2 * glint) + .082 * burst;
        if (h < -.32)
          k = .13 + .34 * air;
        b.blend(dest, refract(k * intensity), ink);
      }
    }

    function bend(column, d, radius, s, alpha) {
      const dx = radius - d, step = 1 / b.scale;
      let dest = column;
      const rows = min(b.height, floor(radius * b.scale + .5));
      for (let j = 0; j < rows; j++, dest += b.width) {
        const dy = radius - (j + .5) * step;
        const h = radius - Math.sqrt(dx * dx + dy * dy);
        if (h > s.floor - .65 && h < s.crest + 3.5)
          water(dest, h, 0, 1, 0, s, alpha);
      }
      // The straight join has the same colour all the way down.
      const end = min(b.height, round(rimDepth * b.scale));
      if (rows >= end) return;
      water(dest, d, 0, 1, 0, s, alpha);
      const tint = b.pixels[dest];
      for (let j = rows + 1; j < end; j++) {
        dest += b.width;
        b.pixels[dest] = tint;
      }
      if (tint && dest >= b.used) b.used = dest + 1;
    }

    function columns(start, end) {
      const inv = 1 / b.scale;
      for (let i = start; i < end; i++) {
        const x = (i + .5) * inv, d = min(x, length - x);
        const a = strength(x) * power;
        if (a < .006) continue;
        const s = sample(x);
        if (d < turn) {
          bend(i, d, turn, s, a);
          continue;
        }
        const first = max(0, floor((s.floor - 1.7) * b.scale));
        const last = min(b.height, 1 + floor((s.crest + 3.5) * b.scale));
        const offset = i + first * b.width;
        water(offset, (first + .5) * inv, inv, last - first, b.width, s, a);
      }
    }

    function clearance(x) {
      return ease((min(x, length - x) - turn - 1.2) / 13);
    }

    function eddy(last) {
      const a = light * curl * ease((turn - 23) / 17);
      if (a < .004) return;
      const centre = last ? length - turn : turn;
      const lip = turn - sample(centre).crest;
      const sign = last ? 1 : -1;
      const t = time * (last ? .79 : .92) + sign * .81;
      for (let j = 0; j < 2; j++) {
        let px = 0, py = 0;
        for (let i = 0; i <= 23; i++) {
          const f = i / 23, angle = 1.571 * f;
          const roll = sin(f * 11 - 4 * t + j * 2.1);
          const swell = sin(3.142 * f);
          const r = lip + .65 + 4.1 * j - swell * (1.45 + 1.71 * roll + burst * 2.7);
          const x = centre + sign * r * sin(angle);
          const y = turn - r * cos(angle);
          const flare = a * swell * (.61 + .39 * roll);
          if (i > 0) {
            b.line(px, py, x, y, 2.81, 0x268bdb, flare * .26);
            b.line(px, py, x, y, .84, j === 0 ? 0xedffff : 0x96f5f8, flare);
          }
          px = x;
          py = y;
          if (j === 0 && (i & 1) !== 0) {
            const h = swell * (1.74 + 4.11 * rand(i + edge) + 3.2 * burst + 1.37 * roll);
            const xx = x - sign * h * sin(angle);
            const yy = y + h * cos(angle);
            bead(b, xx, yy, .79 + .37 * roll, flare);
            if (i === 9 || i === 15) gleam(b, xx, yy, 5.4, flare * flare, i === 9 ? 0xffd9a0 : 0x96f5f8);
          }
        }
      }
    }

    // Short glances of foam link adjacent crests. A drop picks one
    // crossing and strikes the surface exactly there.
    function foamLine(x, s, seed, a) {
      const value = s.shine * s.shine * (.3 + 1.13 * s.flux);
      const bright = a * unit(.32 * s.flux + value + .45 * burst);
      const sign = rand(seed) < .43 ? -1 : 1;
      const dx = (2.6 + rand(seed + 2) * 6.6) * sign;
      const y = s.crest, right = sample(x + dx, beside).crest;
      const tint = rand(seed + 4) > .91 ? 0xffd9a0 : 0x96f5f8;
      b.line(x, y - .15, x + dx, right, .66, tint, bright * .84);
      if (value > .27)
        b.line(x + .17 * dx, y - .7, x + .71 * dx, y * .42 + right * .58 - .9, .61,
           0xedffff, a * unit(2.4 * (value - .27)));
      const spray = a * ease((s.flux + .43 * s.shine - .83) / .55);
      if (spray > .014) {
        const z = .5 + .5 * sin(time * 5.4 + seed);
        b.light(x, y, 4.31, 0x6fbeff, .41 * spray);
        bead(b, x + sign * 1.4, y + .77 + 2.4 * z, .87, spray);
        b.light(x + sign * 2.6, y + z * 5.21, .82, 0xedffff, spray * .79);
        b.light(x - sign * 1.4, y - 1.8 * z, .72, 0xedffff, spray);
      }
      if (seed % 7 === 0)
        gleam(b, x, y, 3.7 + rand(seed + 7) * 3.8, bright * s.flux, tint);
    }

    function fall(x, s, seed, a) {
      if (a < .008) return;
      const depth = rand(seed + 2);
      let t = time * (.81 + .59 * depth) + 19 * rand(seed);
      t -= floor(t);
      const y = s.crest;
      const radius = .48 + 1.09 * depth;
      const rain = a * (.33 + .67 * depth);
      if (t < .61) {
        const p = t / .61, dist = max(0, b.depth - y - 1.1) *
                    (.68 + .32 * rand(seed + 6)) * (1 - p * p);
        const path = .146 + wind * .094 + .074 * depth;
        const px = x + path * dist, py = y + dist;
        const length = (2 + 8.1 * depth) * p;
        const k = rain * ease(p * 4.1) * ease((b.depth - py - 1.3) / 9) * clearance(px);
        b.line(px, py, px + path * length, py + length, .85, 0x268bdb, .71 * k);
        b.line(px, py, px + path * length * .55, py + length * .55, .57, 0xc5fbff, k);
        if (depth > .68)
          bead(b, px, py, radius, k);
        else
          b.light(px, py, radius, 0xedffff, k);
        return;
      }
      const age = (t - .61) / .39;
      const life = 1 - ease(age);
      const arc = 4 * age * (1 - age);
      const height = (4.1 + 4.69 * depth) * weight * arc;
      const alpha = life * rain;
      b.light(x, y, 4.6 + 3.1 * depth, 0x55e9ef, alpha * .59);
      b.line(x, y, x - 1.4 * age, y + height * .67, .81, 0x6fbeff, alpha);
      bead(b, x - 1.4 * age, y + height, radius * .83, alpha);
      for (let i = -1; i <= 1; i += 2) {
        const px = x + i * age * 16, py = sample(px).Crest;
        b.line(px, py, x + i * age * 8, (py + y) * .5 - .81, .69, 0xedffff, alpha);
        b.light(x + i * (age * 6 + .31), y + height * .58, radius * .72, 0x96f5f8, alpha);
      }
    }

    function leap(x, s, seed, a) {
      const r = rand(seed + 8), delay = rand(seed + 1) * .117;
      const t = unit((u - delay) / (.48 + r * .49));
      if (t <= 0 || t >= 1) return;
      const arc = t * (1 - t) * 4;
      const h = max(0, b.depth - s.crest - 6);
      const dy = arc * h * (.07 + .69 * r * r);
      const dx = (rand(seed + 3) - .41) * (23 + 104 * q) * t;
      const y = s.crest, px = x + dx, py = y + dy;
      const alpha = a * clearance(px) * ease(t / .13) * (1 - ease((t - .46) / .54));
      const tail = (.36 + .38 * s.flux) * (1 - ease((t - .13) / .38));
      const radius = (1.1 + 1.79 * rand(seed + 9)) * (1 - t * .62);
      if (tail > .01) {
        const under = py - dy * tail;
        b.line(px - dx * tail, under, px, py, 1.27, 0x124b82, .77 * alpha * tail);
        b.line(px - dx * tail * .72, py - dy * tail * .8, px, py, .66, 0x96f5f8, alpha * tail);
        b.light(px - dx * tail * .32, py - dy * tail * .31, radius * .72, 0xedffff, alpha);
      }
      if (seed % 9 === 0) {
        b.light(px, py, 6.1, 0xffd9a0, alpha * .32);
        b.light(px, py, radius, 0xffd9a0, alpha);
        b.light(px, py, radius * .52, 0xedffff, alpha);
      } else if (r > .79) {
        lens(b, px, py, radius, .18, dx * .005, time, alpha);
        for (let j = 1; j <= 4; j++) {
          const xx = px + arc * (rand(seed + 33 * j) - .5) * 16.4;
          const yy = py - dy * (.041 + rand(seed + 51 * j) * .47);
          b.light(xx, yy, 1.4 - .16 * j, j === 3 ? 0x55e9ef : 0xc5fbff, alpha);
        }
      } else
        bead(b, px, py, radius, alpha);
    }

    function rollers() {
      const active = light * ease((q - .36) / .55) * (1 - ease((u - .26) / .46));
      if (active < .01) return;
      const count = floor(length / 204) + 1;
      for (let i = 0; i < count; i++) {
        const key = 101 * i + edge * 8023 + 41;
        const v = time * (.39 + .19 * rand(key)) + 13 * rand(key + 1);
        const t = v - floor(v), dir = rand(key + 2) < .28 ? -1 : 1;
        const x = length * (i + .18 + .56 * rand(key + 3)) / count + (t - .5) * dir * 93;
        const d = min(x, length - x);
        const crest = ease(t / .41) * (1 - ease((t - .45) / .55));
        const a = ease((d - turn) / 49) * strength(x) * active * crest;
        if (a < .01) continue;
        const head = sample(x);
        const r = .53 + .47 * rand(key + 4), slope = rand(key + 8);
        const width = dir * (16 + 23 * crest + burst * 15) * (1.17 - .41 * slope);
        let rise = min((b.depth - head.crest - 8) * .61, (4 + 6 * q + slope * 9 + 12 * burst) * r);
        rise *= .31 + .69 * crest;
        const y = head.crest;
        let depth = y;
        const tip = .03 + t * .45 + .16 * slope;
        const curlBack = .17 + .48 * slope * ease(t * 2.04);
        for (let k = 0; k <= 5; k++) {
          const f = k / 5, trail = t * 9 + 4.31 * f;
          const h = rise * (1 - .67 * f + .069 * cos(trail));
          const nose = tip + .061 * sin(trail) - .18 * f;
          const under = .31 + .21 * f + .11 * sin(trail);
          let px = x - width * (1.04 - .79 * f);
          let py = sample(px).crest - 1.3;
          const foot = py - y;
          const near = sample(x + .47 * (px - x)).crest - y - 1.3;
          const tone = refract(.36 + .62 * Math.pow(1 - f, 3) + f * f * .36);
          for (let j = 1; j <= 19; j++) {
            const p = j / 19, z = min(1, j / 12);
            const z2 = (j - 12) / 7;
            const ax = j <= 12 ? cubic(-1.04 + .79 * f, -.13 + .26 * f, -.32, nose, z) :
                       cubic(nose, nose + .35, nose + .45, nose + .37 - curlBack, z2);
            const ay = j <= 12 ? ease(z) : cubic(1, 1, 0, under, z2);
            const pos = x + width * ax;
            const anchor = foot + (near - foot) * ease(z * 2.51);
            depth = y + h * ay - .61 * f + anchor * (1 - ease(z * 1.21));
            const opacity = a * min(clearance(pos), clearance(px)) * ease(p * 6) * (1 - ease((p - .69) / .31));
            const shade = .75 + .25 * cos(p * 21 + trail * 1.4);
            const wide = .72 + .15 * h * (1 - p);
            b.line(px, py, pos, depth, wide * 1.9, 0x124b82, opacity * .32);
            b.line(px, py, pos, depth, wide, tone, opacity * shade);
            if (k === 1 || k === 5)
              b.line(px, py - .39, pos, depth - .39, .55, 0x96f5f8, opacity * shade);
            px = pos;
            py = depth;
          }
        }
        for (let k = 0; k < 17; k++) {
          const distance = rand(key + k + 16);
          const z = rand(key + k + 41) * .65 + .33 * t;
          const xx = x + width * (tip + .77 * z - .31 * distance);
          const yy = y + rise * (1.03 + distance * (.64 + burst * .71) * sin(z * PI)
                      - 1.11 * z * z);
          const vis = a * clearance(xx) * (1 - z * z) * ease((b.depth - yy - 2) / 3);
          bead(b, xx, yy, .57 + 1.06 * rand(key + k), vis);
          if (k % 4 === 0)
            b.line(xx, yy, xx - width * .083, yy - .6, .61, 0x96f5f8, vis);
        }
      }
    }

    const from = max(0, floor((half - reach) * b.scale));
    const to = min(b.width, 1 + floor((half + reach) * b.scale));
    columns(from, to);
    eddy(false);
    eddy(true);
    rollers();
    const rain = 1 - ease(u / .153), white = 1 - ease((u - .32) / .49);
    const count = floor(length / 6.1) + 1;
    for (let i = 0; i < count; i++) {
      const seed = 37 * i + 331 * edge;
      const x = (i + .09 + .82 * rand(seed)) * length / count;
      const d = min(x, length - x);
      const a = light * strength(x) * ease((d - turn) / 11);
      if (a < .007) continue;
      const s = sample(x);
      const density = ease((q + .2 - .85 * rand(seed + 7)) / .36);
      foamLine(x, s, seed, a * (.27 + .73 * q) * white);
      if ((i & 1) === 0)
        fall(x, s, seed, a * rain * density);
      if (u > 0)
        leap(x, s, seed, a * density);
    }
    if (!vertical && turn > 0) {
      // Only the straight ends stop at the join. A breaking wave can
      // still reach the full depth of the band between the bends.
      c.beginPath();
      c.rect(0, 0, length, join);
      if (length > 2 * bendRadius) c.rect(bendRadius, 0, length - 2 * bendRadius, room);
      c.clip();
    }
    b.present(c);
  }

  const caret = {
    shade : "#124b82", tint : "#57e8f8",
    mark(c, x, y, angle, r, a, light) {
      const dx = cos(angle) * r, dy = sin(angle) * r;
      line(c, x, y, x - 2.33 * dx, y - 2.33 * dy, .86 * r, light ? "#124b82" : "#44bce7", .88 * a);
      dot(c, x, y, 1.37 * r, "#124b82", a);
      dot(c, x + .14 * dx, y + .17 * dy, r, "#28cfe2", a);
      dot(c, x + .39 * dx, y - .42 * r, .49 * r, "#edffff", a);
      dot(c, x - dx * 2.3, y - dy * 2.3, .55 * r, light ? "#12518f" : "#aff9ff", a);
    }
  };
  Wisp.themes.monsoon = {caret, ownFade : true, ink : Wisp.letterTile(22, 28, 36, droplet), rim : shore};
})();
