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

  // The letter uses the same small transparent flame and smoke surfaces
  // as the Windows design. Neither needs the large charge texture.
  let flame, smoke, letterPalette;
  function lick(s, width, length, x, y, lean, wave, a) {
    if (a < .01 || length < .8 || width < .15) return;
    const root = s.height * .5 + y * s.scale, start = max(0, floor(root - length * s.scale));
    const end = min(s.height, floor(root + .52 * width * s.scale + 1));
    for (let j = start; j < end; ++j) {
      const lift = (root - j - .5) / s.scale, v = unit(lift / length);
      const curl = sin(7.2 * v - wave), roll = cos(13.6 * v - 1.37 * wave);
      const drift = lean * v + width * v * (.79 * curl + .36 * roll);
      const centre = s.width * .5 + (x + drift) * s.scale;
      const radius = width * (1 - v) * (.86 + .27 * curl + .15 * roll) + .17;
      const heat = (1 - .63 * v) * unit(1 + lift * 2 / width);
      const crease = .53 * cos(wave * .83 - 9.8 * v);
      const left = max(0, floor(centre - radius * s.scale - 1));
      const right = min(s.width, floor(centre + radius * s.scale + 1));
      for (let i = left; i < right; ++i) {
        const d = (i + .5 - centre) / (radius * s.scale);
        const ridge = max(0, 1 - 2.65 * abs(d - crease));
        const fuel = heat - d * d * .75 + .25 * ridge;
        const alpha = unit(fuel * 2.7) * (1 - ease((v - .78) / .22));
        if (alpha > 0) s.blend(j * s.width + i, letterPalette[floor(511 * unit(fuel))], 255 * a * alpha);
      }
    }
  }

  function ashCurl(c, wind, u, a) {
    const show = ease(u / .23) * a;
    if (show < .015) return;
    const s = smoke ||= new Wisp.Surface();
    s.start(42, 46, 2);
    for (let i = 0; i < 3; ++i) {
      const phase = 2.1 * i + wind, lift = u * (10 + 5 * i);
      const length = 11 + 3.2 * i + 17 * u, spread = 3.2 + 6.7 * u;
      for (let j = 0; j < s.height; ++j) {
        const v = (40 - (j + .5) / s.scale - lift) / length;
        if (v <= 0 || v >= 1) continue;
        const angle = v * 6.1 - u * 6.7 + phase;
        const fold = sin(angle) + .26 * sin(angle * 2.8);
        const centre = spread * ((i - 1) * .48 + v * (.78 * fold + .69 * wind));
        const width = (.83 + v * 1.92 + u * 2.6) * (.78 + .37 * cos(angle * 2.1));
        const density = 4 * v * (1 - v) * show, rim = .39 * cos(angle * 1.4);
        const x0 = max(0, floor((21 + centre - width) * s.scale));
        const x1 = min(s.width, floor((21 + centre + width) * s.scale + 1));
        for (let k = x0; k < x1; ++k) {
          const d = ((k + .5) / s.scale - 21 - centre) / width;
          const gas = max(0, 1 - d * d), lit = max(0, 1 - 2.7 * abs(d - rim)), p = j * s.width + k;
          s.blend(p, 0x594042, 113 * density * gas);
          s.blend(p, 0xffebd5, 128 * density * gas * (.31 + lit * lit));
        }
      }
    }
    s.finish(false);
    c.globalAlpha = 1;
    c.drawImage(s.canvas, -21, -40, 42, 46);
  }

  function wildfire(c, p, u, a, _rise, light) {
    const {x, y, h, w, salt, back} = p;
    if (a < .01 || h <= 0) return;
    const scale = h / 22, wind = 2 * rand(salt + 13) - 1, lip = w * .44 / scale;
    c.translate(x, y + h * .405);
    c.scale(scale, scale);
    const slide = ease((u + .025) / .24), root = back ? 1.4 * wind : lip * (2 * slide - 1);
    const hot = a * (1 - ease((u - (back ? .08 : .36)) / (back ? .39 : .55)));
    const rise = 1 - (1 - u) * (1 - u), flare = ease((u + .03) / .32);
    const length = back ? 14 * (1 - ease(u / .56)) : (20 + 3 * wind) * flare;
    const lift = back ? 9 * u : 3 * u, wave = wind * 3 + u * 9;
    const left = back ? -lip * (1 - slide) : -lip, right = back ? -left : root;
    glow(c, root, -3 - lift, 12, "#ff5b0e", .78 * hot);
    line(c, left, 0, right, 0, 2.08, "#9f3817", .79 * hot);
    line(c, left, -.38, right, -.38, .94, "#ffb235", hot);
    if (length > 1 && hot > .02) {
      const s = flame ||= new Wisp.Surface(), b = back ? 5.1 * (1 - u) : 3.25;
      if (!letterPalette) letterPalette = palette || temper();
      s.start(32, 58, 2);
      lick(s, b, length, 0, -lift, wind * 3.1, wave, .97 * hot);
      lick(s, b * .55, length * .71, -b * .53, -lift, -3.6, wave + 3.2, .86 * hot);
      lick(s, b * .45, length * .82, b * .66, -lift, 3, wave + 1.86, .81 * hot);
      s.finish(false);
      c.globalAlpha = 1;
      c.drawImage(s.canvas, root - 16, -29, 32, 58);
    }
    glow(c, root, -1.4 - lift, 5.5, "#ffb235", hot);
    line(c, root - .94, -.6 - lift, root + .64, -1.6 - lift, 1.16, "#fff6d4", hot);
    if (back) ashCurl(c, wind, u, a);
    for (let i = 0; i < (back ? 11 : 7); ++i) {
      const id = salt + i * 31, f = rand(id + 7), b = rand(id + 17), side = f * 2 - 1;
      const travel = ease((u + .04 - b * .065) / .78), drift = (back ? 17 : 9) * travel + 2;
      const px = (back ? 0 : root) + side * drift + 2 * travel * sin(wave + i);
      const py = -(2 * b + (back ? 17 + 30 * b : 11 + 20 * b) * (.63 * travel + .37 * rise));
      const heat = 1 - ease((u - .14 - f * .29) / .46), bright = a * (.69 + .31 * b);
      const size = (.75 + 1.02 * b) * (1 - .4 * u);
      if (i % 2 === 0) line(c, px - 1.86 * side, py + 3.8 * b, px, py, .72, "#ff5b0e", bright * heat);
      flake(c, px, py, -1.57 + side * (.59 + u * (back ? 4 : 1)), size, bright, heat, light);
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

  function temper() {
    const keys = [0x471f22, 0x791a0b, 0xc82a08, 0xed410b, 0xff7213, 0xffa125, 0xffd853, 0xffe896, 0xfff8ce];
    const table = new Uint32Array(512);
    for (let k = 0; k < 512; k++) {
      const a = keys[k >> 6], b = keys[(k >> 6) + 1], v = k % 64;
      for (let shift = 0; shift < 24; shift += 8) {
        const value = (((a >> shift) & 255) * (64 - v) + ((b >> shift) & 255) * v) >> 6;
        table[k] |= value << shift;
      }
    }
    return table;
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
    palette = letterPalette || temper();
    for (let k = 0; k < 512; k++) {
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
    const half = length * .5, reach = 14 + (half + 32) * grow;
    // Charge already integrates speed. Keep the same forward travel as Windows.
    const travel = 25 * t;
    const skew = side ? (edge === 1 ? 1 : -1) : .15;
    const off = 256 * (edge * 53 + skew * (side ? 1.97 : 1) * travel) | 0;
    const yA = 256 * (79 * edge - travel) | 0, yB = 256 * (130 + travel * 1.59) | 0;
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
    s.peel(edge, q, phase, u);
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

  // Warm the 256 KiB texture a few rows at a time, only while Wildfire's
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

  // Selection rides outside the glyphs. Match Warlord.Select in the desktop artist.
  function selection(c, {left, right, top, bottom}, k, s, a, sign, first, light) {
    const w = right - left, end = sign < 0 ? left : right;
    line(c, left, top, right, top, .81 * s, "#b36735", .78 * a);
    line(c, left, bottom + .31 * s, right, bottom + .31 * s, 1.94 * s, "#411b16", .72 * a);
    line(c, left, bottom - .16 * s, right, bottom - .16 * s, .83 * s, "#ff5b0e", a);
    line(c, end, top, end, bottom, .85 * s, "#b36735", .86 * a);
    const n = min(19, floor(w / (11 * s)));
    for (let i = 0; i < n; i++) {
      const f = rand(i * 19 + 43), l = left + w * (i + .19 + .27 * f) / n;
      const d = min(4.6 * s, w * .33 / n), heat = .38 + .62 * ease(1 - abs(l - k) / (25 * s));
      facet(c, l, bottom, l + d, bottom, l + d * .16, bottom + s * (.52 + f), "#ffb235", a * heat);
      line(c, l, top, l + d * .6, top, .48 * s, "#ffb235", .72 * a);
    }
    const span = min(w * .33, s * 7.4);
    line(c, max(left, k - span), bottom, min(right, k + span), bottom, .84 * s, "#fff4b6", a);
    glow(c, k, bottom, 6.4 * s, "#ff5b0e", .67 * a);
    flake(c, k, bottom, 0, 1.45 * s, a, 1, light);
    if (!first) return;
    const crest = left + right - k, step = min(span, 4.2 * s);
    for (let i = -2; i <= 2; i++) {
      const t = 1 - abs(i) * .29, x = min(right, max(left, crest + step * i));
      const lift = s * t * (3.6 + 1.8 * sin(.17 * (k - left) / s + 2 * i));
      curve(c, x, top, x + 3 * s, top - lift * .4, x - 1.6 * s, top - lift * .8,
            x + s * sign, top - lift, 1.4 * s, "#d14713", t * a * .83);
      line(c, x, top, x + s, top - lift * .45, .84 * s, "#ffb235", t * a);
    }
    flake(c, end + 1.12 * sign * s, bottom + 1.13 * s, sign < 0 ? 2.7 : .43, 1.78 * s, a, 1, light);
  }

  const caret = {
    selection,
    shade : "#9f3817", tint : "#ff650e",
    mark(c, x, y, angle, r, a, light) {
      flake(c, x, y, angle, r * 1.3, a, .93, light);
      if (r > 1.5) glow(c, x, y, 1.2 * r, "#ffc43d", .86 * a);
    }
  };
  Wisp.themes.warlord = {caret, ink : wildfire, rim : fire, prepare};
})();
