// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
(() => {
  "use strict";
  const {abs, min, max, floor, sin, cos, PI} = Math;
  const {ease, unit, rand, line, glow, curve, facet} = Wisp.ink;
  const {strip} = Wisp;

  function flake(c, x, y, angle, r, a, heat, light) {
    if (a < .01 || r < .09) return;
    const dx = r * cos(angle), dy = r * sin(angle);
    if (heat > .31) glow(c, x, y, 2.86 * r, "#ff5b0e", .54 * a * heat);
    facet(c, x - 1.56 * dx, y - 1.56 * dy, x + .87 * dx, y + .87 * dy, x - dy * .61, y + dx * .61,
          "#322930", .81 * a);
    facet(c, x - dx, y - dy, x + dx, y + dy, x + dx * .34 + dy * .51, y + dy * .34 - dx * .51,
          heat > .61 ? "#ff5b0e" : "#b36735", a);
    line(c, x - .9 * dx, y - .9 * dy, x + .79 * dx, y + .79 * dy, .21 + .49 * r, "#9f3817", .86 * a);
    line(c, x - .25 * dx, y - .25 * dy, x + .79 * dx, y + .79 * dy, .22 + .39 * r,
         light ? "#f77c0a" : "#ffb235", a * heat);
    if (r > 1.14)
      line(c, x + .28 * dx, y + .28 * dy, x + .72 * dx, y + .72 * dy, .16 + .21 * r, "#fff6d4", a * heat);
  }

  // A spark runs along the baseline. On deletion it cools into ash.
  function warlord(c, p, u, a, _rise, light) {
    const {x, y, h, w, salt, back} = p;
    const s = h / 22, rise = ease(u / .94), lip = x + .43 * w, base = y + h * .407;
    const hot = 1 - ease((u - .23) / .6), blaze = a * hot, lean = rand(salt + 13) - .5;
    if (!back) {
      const end = lip - (1 - ease(u / .3)) * w * .84;
      glow(c, end, base - h * .1, h * .44, "#ff5b0e", .64 * blaze);
      line(c, x - .39 * w, base + .39 * s, end, base + .39 * s, 1.67 * s, "#9f3817", .82 * blaze);
      line(c, x - .31 * w, base, end, base, .83 * s, "#ffb235", blaze);
      const length = h * ease((u + .04) / .45) * (.69 + .22 * lean);
      const top = base - length, wind = (sin(6 * u + lean) + lean) * h * .19;
      curve(c, end - 2 * s, base, end + 6 * s, base - length * .43, end - 2.5 * s, top + length * .2,
            end + wind, top, s * 1.57, "#d14713", blaze * .78);
      curve(c, end - s, base, end + 5 * s, base - length * .34, end - 1.64 * s, top + length * .14,
            end + wind, top, .72 * s, light ? "#ed7011" : "#ffb235", blaze * .95);
      const curl = end + wind + h * (.11 + .06 * lean);
      curve(c, end - 1.83 * s, base, curl + s, base - .4 * length, end + .22 * wind, top + .54 * length,
            curl, top + .19 * length, s * .81, "#ff5b0e", .71 * blaze);
      curve(c, end, base, end + 3.2 * s, base - .17 * length, end + s, base - .41 * length,
            end - .18 * wind, top + .39 * length, s * .59, "#fff6d4", .94 * blaze);
      glow(c, end, base - length * .26, .24 * h, "#ffb235", .54 * blaze);
      flake(c, end + .47 * s, base - .11 * length, -.91, s * 2.35, blaze, 1, light);
    } else {
      const lift = h * rise, xx = x + 3 * lean * s;
      glow(c, xx, base - lift * .84, h * .54, "#99584b", .33 * a);
      glow(c, xx, base - .25 * h, h * .39, "#ff5b0e", .56 * blaze);
      for (let i = 0; i < 7; i++) {
        const f = rand(salt + i * 17 + 9), r = rand(salt + 31 * i + 4), v = (i + 1) / 7;
        const ax = xx + (r - .5) * (.52 * w + .77 * lift) + lift * .13 * sin(v * 5 + u * 4);
        const ay = base - .11 * h - (.23 + v * 1.39) * lift;
        const size = h * (.074 + .15 * u + .09 * f), strength = a * (1 - .66 * v);
        glow(c, ax, ay, size * 1.38, "#655b64", .36 * strength);
        glow(c, ax + size * .31, ay - size * .34, size, light ? "#875441" : "#d9d9d8", .45 * strength);
        if (i % 2 === 0) {
          const drift = size * (.59 + r);
          curve(c, ax - size * .5, ay, ax + size * .45, ay - size * .31, ax + drift, ay - size * .9,
                ax + drift * .63, ay - size * 1.14, s * .81, light ? "#80432d" : "#f5d5b4", .46 * strength);
        }
      }
    }
    for (let i = 0; i < (back ? 10 : 6); i++) {
      const id = salt + i * 31, f = rand(id + 7), b = rand(id + 17), d = rand(id + 3) - .5;
      const xx = (back ? x : lip) + (f - .5) * (w * .96 + h * rise * (back ? 2.19 : .95));
      const yy = base - h * (.12 * b + (.31 + (back ? 1.89 : .91) * b) * rise);
      const turn = back ? -1.6 + d * 2.4 + u * (2 + 6 * d) : -1.45 + d * .94 + u * .6;
      const size = s * (.69 + 1.46 * b) * (1 - .37 * u);
      const energy = back ? .11 + hot * (.23 + .91 * f) : (.53 + f * .43) * hot;
      if (back) {
        glow(c, xx, yy, h * (.076 + .18 * u), "#b19c92", .3 * a);
        if (b > .48)
          line(c, xx, yy + size * .32, xx - d * size * 2, yy + size * 2.74, s * .62,
               "#ff8a23", a * hot * .49);
      }
      flake(c, xx, yy, turn, size, a * (.44 + .55 * b), energy, light);
    }
  }

  const ash = 0xac7762, copper = 0xd14713, amber = 0xff8a23, core = 0xfff4b6;
  const lens = new Float32Array(512), fringe = new Float32Array(256);
  let heat, palette, heatRow = 0;

  // A 512 px tile, advected twice at different speeds. Use the same seeded
  // lattice and fixed-point sampling as the Windows renderer.
  function noise(x, y, step) {
    x /= step;
    y /= step;
    const u = floor(x), v = floor(y), mask = 512 / step - 1;
    const s = ease(x - u), t = ease(y - v);
    const a = u & mask, b = (u + 1) & mask, m = (v & mask) * 512, n = ((v + 1) & mask) * 512;
    return ((1 - s) * rand(a + m) + s * rand(b + m)) * (1 - t) +
        ((1 - s) * rand(a + n) + s * rand(b + n)) * t;
  }

  function makeHeat(rows = 512) {
    if (!heat) heat = new Uint8Array(512 * 512);
    const until = min(512, heatRow + rows);
    for (let y = heatRow; y < until; y++)
      for (let x = 0; x < 512; x++) {
        const s = x + 34 * (noise(x + 151, y, 32) - .5) + 11 * (noise(x, y + 33, 16) - .5);
        const t = y + 22 * (noise(x + 31, y - 9, 32) - .5);
        const n = .48 * noise(s, t, 32) + .29 * noise(s - 5, t + 9, 16) + .15 * noise(s + 13, t - 47, 8) +
            .06 * noise(s, t, 4) + .02 * noise(s + 5, t, 2);
        heat[y * 512 + x] = 255 * unit(.5 + (n - .5) * 1.8);
      }
    heatRow = until;
    if (until < 512) return;
    const keys = [0x471f22, 0x791a0b, 0xc82a08, 0xed410b, 0xff7213, 0xffa125, 0xffd853, 0xffe896, 0xfff8ce];
    palette = new Uint32Array(512);
    for (let k = 0; k < 512; k++) {
      const a = keys[k >> 6], b = keys[(k >> 6) + 1], v = k % 64;
      for (let shift = 0; shift < 24; shift += 8) {
        const value = (((a >> shift) & 255) * (64 - v) + ((b >> shift) & 255) * v) >> 6;
        palette[k] |= value << shift;
      }
      const d = k / 139;
      lens[k] = max(0, 1 - abs(d - .94) * 4.8) * .43 - max(0, 1 - abs(d - 1.17) * 3.6) * .29;
      if (k < 256) fringe[k] = .24 * max(0, 1 - abs(k / 155 - .47) * 5);
    }
  }

  function sample(fx, fy) {
    const x = (fx >> 8) & 511, x1 = (x + 1) & 511, y = (fy >> 8 & 511) << 9, y1 = (y + 512) & 262143;
    const a = fx & 255, b = fy & 255;
    const u = heat[y + x] * (256 - a) + heat[y + x1] * a, v = heat[y1 + x] * (256 - a) + heat[y1 + x1] * a;
    return (u * (256 - b) + v * b) >> 16;
  }

  function mean(a, b) {
    return (a & b) + (((a ^ b) & 0xfefefefe) >>> 1);
  }

  // Preserve the detailed base of the fire at every scale. Interpolate
  // the taller, softer sheet between the sampled rows at high density.
  function fill(s, limit, boundary, step) {
    const px = s.pixels, w = s.width;
    for (let j = boundary; j < limit; j++) {
      const end = (j + 1) * w;
      if ((j - boundary) & 1) {
        if (j + 1 >= limit) continue;
        for (let i = j * w; i < end; i += step) px[i] = mean(px[i - w], px[i + w]);
      }
      if (step === 2)
        for (let i = j * w + 1; i + 1 < end; i += 2) px[i] = mean(px[i - 1], px[i + 1]);
    }
  }

  function fire(c, length, room, edge, q, phase, beat, u, light, show) {
    if (!palette) makeHeat();
    const s = strip(c, length, room, edge, u);
    const side = edge % 2 === 1, bottom = edge === 2;
    const charge = ease((q - .09) / .9), blow = ease(u / .145) * (1 - ease((u - .15) / .46));
    const spent = ease((u - .19) / .59), t = phase + 1.45 * u;
    const grow = ease((q - .09) / .61), forcing = .90 + .10 * beat;
    const lift = 1 + blow * (.22 + .70 * charge);
    const height = (4 + 42 * charge * forcing) * lift * (bottom ? 1 : side ? .78 : .53);
    const half = length * .5, reach = 14 + (half + 32) * grow, speed = 25 * (.64 + .36 * q);
    const skew = side ? (edge === 1 ? 1 : -1) : .15;
    const off = 256 * (edge * 53 + skew * (side ? 1.97 : 1) * speed * t) | 0;
    const yA = 256 * (79 * edge - speed * t) | 0, yB = 256 * (130 + speed * 1.59 * t) | 0;
    const unitPx = 1 / s.scale, lean = 256 * unitPx * skew * (.16 + .23 * blow) | 0;
    const dx = 256 * unitPx * 1.18 | 0, dy = 256 * unitPx * (side ? .85 : .70) / lift | 0;
    const flare = blow * (.28 + .61 * q), burn = ease((q - .18) / .43) * (1 - spent);
    const coil = .46 + .54 * ease((q - .01) / .28), cooling = max(0, spent * 1.24 - .24);
    show *= 1 - ease((u - .36) / .64);
    if (show < .001) return;
    const bedLight = bottom ? show : show * ease((q - .15) / .27);
    const stepX = s.scale >= 1.3 && s.width > 650 ? 2 : 1, stepY = stepX === 2 || blow > .23 ? 2 : 1;
    const boundary = floor(7 * s.scale) + 1;
    const limit = min(s.height, burn <= .004 ? boundary : Math.ceil((height * 1.47 + 7) * s.scale));
    const edgeFade = 1 / max(.5, 8 * s.scale);
    for (let i = 0; i < s.width; i++) {
      const x = (i + .5) * unitPx, dist = bottom ? abs(x - half) : min(x, length - x);
      const bend = side ? ease(dist / 47) : 1;
      const fade = bedLight * ease((reach - dist) / min(40, reach)) * (.94 + .06 * bend);
      if (fade < .001) continue;
      const seed = floor(x * 128) + edge * 1271;
      const grit = sample(seed * 4, 51126), bed = 1.38 + .008 * grit + 1.2 * q;
      const base = sample(seed, 10381 + edge * 512);
      const hot = (.66 + .44 * charge) * (.52 + .003 * grit) + .12 * beat + .4 * flare;
      const coal = sample(seed * 9 + 2987, 4481 + (seed / 3 | 0)) / 255;
      const shine = ease((q - .67) / .29) * (.36 + .64 * coal);
      const arc = blow * charge * ease((base - 75) / 142), tear = (.45 + .55 * coal) * blow;
      const fuel = height * (.52 + .00364 * base) * (.11 + .89 * bend), tail = 2.07 / fuel;
      const opacity = burn * fade * (.26 + .74 * bend);
      let last = min(limit, floor((fuel * 1.18 + 7) * s.scale));
      if (stepX === 2 && (i & 1) && i + 1 < s.width) last = min(last, boundary);
      for (let j = 0, step = 1, p = i; j < last; j += step, p += s.width * step) {
        const y = (j + .5) * unitPx, z = y - bed, mask = min(1, (s.height - 1 - j) * edgeFade);
        if (j === boundary) step = stepY;
        if (z < 1.15) {
          const crack = max(0, 1 - abs(z) * .85);
          const k = 415 * (.19 * hot + .38 * crack * coil + .24 * coal + .37 * flare) * (1 - spent) *
              (z < -.25 ? .24 + .67 * coal : 1) | 0;
          const alpha = fade * (112 + 84 * hot + 63 * crack) * mask * (1 - .19 * cooling);
          s.blend(p, k < 40 ? 0x231821 : palette[min(511, k)], alpha);
        }
        if (opacity < .004) continue;
        const n = sample(i * dx + off + j * lean, yA + j * dy);
        const m = sample(i * dx * 2 - (off / 2 | 0) - j * lean + n * 11, yB - 2 * j * dy);
        const fold = lens[n + (m >> 3)] * (.36 + .64 * q);
        const root = unit(z * .83 + .45);
        const thick = .34 + n * .0066 + m * .0031 - y * tail + arc * .13 + fold * root;
        if (thick <= 0) {
          if (thick > -.36 && y > 6) s.blend(p, 0x805453, opacity * mask * (1 + thick * 2.77) * 13);
          continue;
        }
        const lip = thick < 1.6 ? fringe[thick * 155 | 0] : 0;
        const radiance = thick + .13 * hot + .08 * beat + flare * .54 - spent * .98 + fold * .41 + lip;
        const k = 151 * (radiance + max(0, 1 - abs(z - 2) * .2) * shine * 1.09) | 0;
        const amount = min(1, thick * .66 + .077 + lip);
        s.blend(p, palette[min(511, max(0, k))], opacity * (.23 + .77 * root) * mask * (42 + 210 * amount) * amount);
        if (z > -.3 && z < 1.3) s.blend(p, core, shine * opacity * (118 + tear * 92) * (1 - abs(z - .5)));
      }
    }
    if (stepY === 2 && burn > .004) fill(s, limit, boundary, stepX);
    cinders(s, edge, q, charge, t, u, reach, show, blow);
    if (!side && q > .25) corners(s, t, u, show, charge, blow);
    if (u > .095) spray(s, edge, q, charge, u, reach, show);
    s.present(c);
  }

  function corners(s, t, u, show, charge, blow) {
    const depth = min(62, s.depth);
    for (let sign = -1; sign <= 1; sign += 2) {
      const start = sign > 0 ? 0 : s.length;
      for (let i = 0; i < 6; i++) {
        const phi = t * 1.21 + i * 1.17 + sign;
        const strength = show * ease(charge / .66) * (.79 + .21 * cos(phi)) * (1 - ease((u - .13) / .47));
        let x = start + sign * 3, y = 3;
        for (let j = 1; j <= 20; j++) {
          const f = j * .05, wave = sin(f * PI);
          const curve = (.8 + .92 * sin(phi + 5.5 * f)) * wave * (1.6 + .7 * i + 3 * blow);
          const xx = start + sign * (1.3 + i * .66 + curve), yy = 3 + (depth - 3) * f;
          const a = strength * (.29 + .31 * wave) * (.34 + .66 * (1 - f));
          s.line(x, y, xx, yy, 4.1, copper, a * .64);
          s.line(x, y, xx, yy, 1.19, i === 1 ? core : amber, a * .63);
          x = xx;
          y = yy;
        }
      }
    }
  }

  function spray(s, edge, q, charge, u, reach, show) {
    const length = s.length, side = edge % 2, bottom = edge === 2;
    const count = floor(length / 5) + 2;
    for (let i = 0; i < count; i++) {
      const k = i * 779 + edge * 8701, h = rand(k), a = rand(k + 1), b = rand(k + 2);
      const f = unit((u - .095 - .2 * b) / (.55 + .28 * h));
      if (f <= 0 || f >= 1) continue;
      const origin = (i + a) * length / count;
      const dist = bottom ? abs(origin - length * .5) : min(origin, length - origin);
      const seed = ease((reach - dist) / 12) * (bottom ? 1 : ease((q - .16) / .30)) * (side ? ease(dist / 20) : 1);
      if (seed < .01) continue;
      const age = 1 - (1 - f) ** 2, push = 1 - (1 - f) ** 3;
      const rise = (.34 + .66 * charge) * (8 + 9 * h + push * (18 + 108 * h)) - 37 * f * f;
      const dx = (a - .49) * age * (22 + 52 * b) + sin(7 * f + i) * 11 * f +
          (side ? (edge === 1 ? -1 : 1) * age * 39 : 0);
      const x = origin + dx, y = rise * (bottom ? 1 : .84), size = .42 + .65 * b;
      const alpha = seed * show * ease((s.depth - y) / 8) * ease(f / .19) * (1 - ease((f - .24) / .76));
      if (alpha < .01) continue;
      if (a > .76) s.light(x, y, size * 5, copper, .38 * alpha);
      s.line(x, y, x - .04 * dx, y - (1 + 4.8 * h) * (1 - f), size, b > .42 ? core : amber, alpha);
    }
  }

  function cinders(s, edge, q, charge, t, u, reach, show, blow) {
    const length = s.length, half = length * .5, side = edge % 2, bottom = edge === 2;
    const count = floor(length / 8) + 1;
    const gust = (19 + 64 * charge) * Math.sqrt(u) * ease(u / .26);
    for (let i = 0; i < count; i++) {
      const k = i * 17 + edge * 39851, a = rand(k), b = rand(k + 2), h = rand(k + 4);
      let x = i === 0 && bottom ? half : (i + a) * length / count;
      const d = bottom ? abs(x - half) : min(x, length - x);
      const vis = ease((reach - d) / 17) * show * (bottom ? 1 : ease((q - .15) / .33)) * (side ? ease(d / 22) : 1);
      if (vis <= .005) continue;
      const age = (t * (.39 + .39 * h) + b) % 1, rise = ease(age), op = sin(age * PI);
      const y = 3 + (.14 + .86 * charge) * (12 + 38 * h) * rise + gust * (.3 + .7 * h);
      const drift = rise * (.25 + charge) * (sin(t * 2 + i) * 6 + 12 * (a - .5)) +
          (side ? (edge === 1 ? -1 : 1) * (18 + u * 13) * rise : 0);
      x += drift;
      const alpha = vis * op * (.37 + .62 * b) * ease((s.depth - y) / 6);
      if (alpha < .002) continue;
      const r = .52 + .53 * h + .23 * blow;
      if (b > .72) {
        s.light(x, y, 4.5 * r, copper, .27 * alpha);
        s.light(x, y, 1.7 * r, amber, alpha);
      }
      s.line(x, y, x - .07 * drift, y - r * (.6 + 2.5 * h + 2 * blow), r,
             b > .72 ? core : b > .2 ? amber : ash, alpha);
    }
    if (bottom) {
      const f = (1 - ease((q - .12) / .42)) * show;
      s.light(half, 3, 14, copper, .64 * f);
      s.light(half, 3, 6, amber, .92 * f);
      s.light(half, 3, 2, core, 1.6 * f);
    }
  }

  // Warm the 256 KiB texture a few rows at a time, only while Warlord's
  // charge page is visible. A direct jump to full power can finish it now.
  let warming = 0;
  function prepare(active) {
    if (warming) cancelAnimationFrame(warming);
    warming = 0;
    if (!active || palette) return;
    const next = () => {
      warming = 0;
      if (palette) return;
      makeHeat(32);
      if (!palette) warming = requestAnimationFrame(next);
    };
    warming = requestAnimationFrame(next);
  }

  Wisp.themes.warlord = {ink : warlord, rim : fire, prepare};
})();
