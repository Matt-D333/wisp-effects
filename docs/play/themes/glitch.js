// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
(() => {
  "use strict";
  const {abs, min, max, floor, round, sin} = Math;
  const {ease, rand, line, dot, glow} = Wisp.ink;
  const {strip} = Wisp;

  // Original 3 by 5 symbols. Precompute the horizontal runs once, then
  // share the same alphabet with the perimeter. No system fonts or text.
  const glyphs = [
    0x29ce, 0x25d5, 0x2aba, 0x62a3, 0x1574, 0x29ab, 0x1aca, 0x2a71, 0x198d, 0x23e2, 0x1aa5, 0x468e,
    0x555a, 0x4ca7, 0x15d6, 0x251d, 0x2b13, 0x559c, 0x4f52, 0x6a99, 0x2c6c, 0x53a3, 0x1c57, 0x5cb1
  ].map(bits => {
    const runs = [];
    for (let y = 0; y < 5; y++, bits >>>= 3) {
      for (let x = 0; x < 3; x++) {
        if (!(bits & (1 << x))) continue;
        const start = x;
        while (x < 2 && (bits & (2 << x))) x++;
        runs.push(start, y, 1 + x - start);
      }
    }
    return runs;
  });
  const glyph = salt => glyphs[Math.floor(rand(salt) * glyphs.length)];
  function symbol(c, x, y, size, salt, hue, a) {
    const runs = glyph(salt), width = max(.52, size * .78);
    for (let j = 0; j < runs.length; j += 3) {
      const xx = x + (runs[j] - 1) * size, yy = y + (runs[j + 1] - 2) * size;
      const end = xx + (runs[j + 2] - .86) * size;
      line(c, xx + width * .29, yy + width * .53, end + width * .29, yy + width * .53, width * 1.45,
           "#003932", .74 * a);
      line(c, xx, yy, end, yy, width, hue, a);
    }
  }
  function glitch(c, p, u, a, _rise, light) {
    const {x, y, w, h, back, salt} = p;
    const step = h / 22, close = ease(u / .64), delta = back ? ease(u / .86) : 1 - close;
    const lip = back ? x : x + .47 * w;
    const scan = y + h * (back ? .31 - .81 * ease(u / .79) : -.406 + close * .8);
    const width = back ? min(w * .8, h * .38) : min(w * .32, h * .18);
    const hit = a * (1 - ease((u - .20) / .55)), burst = ease(1 - Math.abs(u - .29) / .36);
    const plasma = light ? "#0894a6" : "#58efff", mint = light ? "#029968" : "#55ff98";
    const flash = light ? "#08cec7" : "#cffff6", green = light ? "#087e61" : "#11cb70";
    glow(c, lip, scan, h * .48, green, hit * .67);
    line(c, lip - width, scan + .48 * step, lip + 2 * step, scan + .48 * step, step * 1.48, "#00332e",
         hit * .7);
    line(c, lip - width, scan, lip + 2 * step, scan, .76 * step, plasma, hit);
    line(c, lip - step, scan, lip + 2 * step, scan, 1.12 * step, flash, hit);
    if (!back) {
      const bright = a * ease((u - .073) / .25) * (1 - ease((u - .45) / .37));
      line(c, x - w * .47, y + h * .42, lip, y + h * .42, step * 1.42, "#007f71", bright);
      line(c, x - w * .29, y + h * .406, lip, y + h * .406, step * .89, mint, bright);
      glow(c, lip, y + h * .42, h * .21, mint, .65 * bright);
      line(c, lip, scan, lip, y - h * .40, .63 * step, green, bright * .66);
    }
    for (let i = 0; i < (back ? 11 : 7); i++) {
      const k = salt + i * 47, b = rand(k), r = rand(k + 1);
      const dir = (back ? b < .45 : i % 4 === 0) ? -1 : 1;
      const pos = (i % 7 - 3) * .108;
      const slip = delta * h * (back ? .17 + 1.12 * r : .19 + .46 * b);
      const xx = x + dir * (slip + w * (back ? .19 : .6));
      const yy = y + h * (pos + (back ? .29 - 1.61 * b : .16) * delta);
      const size = step * (.64 + .58 * r);
      const f = a * (.53 + .47 * r) * (back ? 1 - .13 * delta : .42 + .58 * delta);
      const hue = i % 4 === 2 ? plasma : mint;
      if (i % 4 === 1 && h >= 11) {
        symbol(c, xx, yy, .86 * size, k, hue, f);
        glow(c, xx, yy, 5.37 * size, hue, f * .47);
      } else {
        const px = xx + dir * size * (.5 + 3.4 * b * delta);
        line(c, xx, yy, px, yy, 3.41 * size, hue, f * .15);
        line(c, xx, yy + .52 * size, px, yy + .52 * size, 1.54 * size, "#00332e", f * .91);
        line(c, xx, yy, px, yy, .89 * size, hue, f);
        if ((back || i === 2) && i % 3 === 2) {
          const tx = px + dir * size * (.74 + burst * 1.58), ty = yy + (tx - px) * .64;
          line(c, px, yy, tx, ty, .6 * size, plasma, f);
          dot(c, tx, ty, .61 * size, flash, f * burst);
        }
        if (i % 3 === 0)
          line(c, px + .43 * size, yy - size, px + size, yy - size, .7 * size,
               i === 0 ? (light ? "#9153cb" : "#b998ff") : flash, f);
      }
    }
  }

  // At ordinary scale each glyph has just a few illuminated rows. Follow
  // their centres continuously in Y instead of rounding the entire symbol.
  const phosphor = {
    mint : 0x55ff98, plasma : 0x58efff, flash : 0xcffff6, grid : 0x00332e,
    green : 0x11cb70, pool : 0x007f71, shift : 0xb998ff
  };
  const daylight = {
    mint : 0x057557, plasma : 0x037b8c, flash : 0x04977c, grid : 0x00312e,
    green : 0x046947, pool : 0x176960, shift : 0x753792
  };
  const pitch = 9.45, rowPitch = 9.3;
  function trace(s, x, y, width, height, rgb, power) {
    if (y + height <= 0 || y >= s.height) return;
    const start = max(0, round(x)), stop = min(s.width, round(x + width));
    if (stop <= start) return;
    const end = y + height, bottom = min(s.height, 1 + floor(end));
    for (let j = max(0, floor(y)); j < bottom; j++) {
      const alpha = power * min(1, end - j, j + 1 - y);
      let p = j * s.width + start;
      for (let i = start; i < stop; i++) s.blend(p++, rgb, alpha);
    }
  }
  function code(s, x, y, salt, rgb, a, size, fault, palette) {
    if (a < .012) return;
    const strokes = glyph(salt), step = size * s.scale;
    const x0 = x * s.scale - step * 1.5, y0 = y * s.scale - step * 2.5;
    const intensity = floor(min(a, 1.15) * (palette === daylight ? 268 : 255)), slip = fault * step * 1.9;
    const shadow = floor(intensity * (palette === daylight ? .96 : .84));
    if (fault > .06) {
      s.block(x - 4 - fault * 4, y + .2, 6 + fault * 7, .75, palette.plasma, a * fault * .66);
      s.block(x + 2, y - .8, 4 + fault * 3, 1, palette.shift, a * fault * .68);
    }
    // Draw the undersides first, then the glowing strokes over them.
    for (let i = 0; i < strokes.length; i += 3) {
      const px = x0 + step * strokes[i] + (strokes[i + 1] === 2 ? slip : 0);
      const py = y0 + step * strokes[i + 1];
      trace(s, px + .38 * step, py + .61 * step, strokes[i + 2] * step + .22, step * 1.12, palette.grid, shadow);
    }
    for (let i = 0; i < strokes.length; i += 3) {
      const px = x0 + step * strokes[i] + (strokes[i + 1] === 2 ? slip : 0);
      const py = y0 + step * strokes[i + 1];
      trace(s, px, py, max(1, strokes[i + 2] * step - .08), max(.91, step * .88), rgb, intensity);
    }
  }

  function column(s, edge, i, x, show, heat, t, q, beat, u, palette) {
    const {mint, plasma, flash, green, pool} = palette;
    const k = edge * 10901 + (i + 10000) * 83, a = rand(k), b = rand(k + 1), r = rand(k + 2);
    const crest = .5 + .25 * sin(.279 * i - .83 * t) + .25 * sin(i * .082 + t * 1.14);
    const far = rand(k + 9), clock = t * (.58 + 1.28 * a) + b * 4;
    const frame = floor(clock + .5), advance = clock - frame;
    const flow = (.5 + .5 * sin(2.23 * t + i * 1.04)) * q;

    // Local sync faults settle into the same grid on release. Rows have
    // stable identities even as the leader crosses the next row boundary.
    const jitter = ease((sin(3.1 * t + i * .36) - .63) / .37) * q * q;
    const sync = ease((u - .011 - .038 * r) / .156);
    const pop = ease((u - .012) / .12) * (1 - ease((u - .13) / .127));
    const fault = (1 - sync) * (jitter + pop) * (.25 + .75 * far);
    const drift = ease((u - .27 - .102 * b) / .504);
    const end = 1 - ease((u - .37 - .24 * a) / .36);
    const step = (.97 + .4 * r) * (1 - sync) + 1.2 * sync;
    const leader = 5.8 + (1 + heat * (8 + 22 * crest + 16 * b)) * (.82 + .18 * flow) + .94 * beat;
    const reach = leader + (round(leader / rowPitch) * rowPitch + 1.4 - leader) * sync;
    const lift = drift * drift * (14 + (20 + 38 * a)) * q;
    const left = x + (1 - sync) * ((r - .5) * 3.1 + sin(t * 1.33 + a * 16) * .8) +
        fault * (r > .55 ? 1 : -1) * 6;
    const center = left + (r - .5) * drift * 10;
    const bright = show * end * (.45 + .55 * far) * (.71 + .39 * crest + .22 * flow);
    if (bright < .004) return;
    const vivid = ease((q - .078) / .22);
    if (far > .46 || r > .86) {
      const back = left + 3.95, ht = (reach + 13) * (.51 + .39 * a);
      const haze = bright * (.53 + .47 * heat) * (.22 + .17 * flow) * (1 - sync);
      s.block(back, 1 + lift * .36, .81, ht, pool, haze);
      s.block(back, ht * .44 + lift * .36, .83, 2 + b * 4, plasma, haze);
      s.block(back + 2, ht + lift * .36, 1, 1.27, mint, haze * 1.5);
    }

    const ground = bright * (1 - ease((u - .225) / .285));
    const rail = ground * (.21 + .39 * flow);
    s.block(center - .69, 1, 1.27, reach * .69, pool, rail * .6);
    if (far > .6) s.block(center + .92, 2 + reach * .37, .74, reach * .35, green, rail * .52);
    s.block(center - 1.17, lift, 2.4, 1.6 + 2.4 * crest, green, ground * .42);
    if (far > .57) s.light(center, 2 + lift * .34, 7.5, mint, ground * .13);
    if (vivid < 1) {
      s.light(center, 4 + lift, 6.8, mint, bright * .54 * (1 - vivid));
      s.block(center - 1.2, 3.8 + lift, 2.6, 1.44, flash, bright * (1 - vivid));
    }
    if (vivid <= .004) return;
    const scan = ease((u - .173) / .45), latency = ease((u - .268) / .21) * q;
    const cursor = 1 + scan * min(13 + 42 * q, s.depth - 14) + latency * (3.1 * crest + 2.3 * flow - 2);
    const fracture = ease((u - .255 - .08 * r) / .36);
    const lane = ease((u - .103) / .10) * (1 - ease((u - .37) / .37));
    if (lane > 0) {
      s.light(center, cursor, 6.3, plasma, lane * show * (.31 + .12 * far));
      let flare = lane * bright;
      const snap = ease((u - .096 - .059 * crest) / .115) * (1 - ease((u - .301) / .227));
      const discharge = flare * snap * (.26 + .59 * heat);
      s.light(center, cursor + 2, 9.1, green, discharge * .46);
      if (far > .27 && discharge > .008) {
        const front = cursor + (4.1 + 33 * a) * (1 - drift) * q;
        const tail = front - cursor, cut = center + (r - .5) * (3 + 36 * fracture);
        const signal = discharge * ease((s.depth - front - 4) / 7);
        s.block(cut - .62, cursor, 1.06, tail, green, .67 * signal);
        s.block(cut + 1.91, front - .73 * tail, .92, .41 * tail, plasma, .72 * signal);
        s.light(cut, front, 6.2, plasma, .54 * signal);
        const salt = k + (floor(reach / rowPitch) - frame) * 137;
        code(s, cut, front, salt, flash, 1.37 * signal, 1.26 + .2 * b, fracture, palette);
      }
      s.block(x - 4.55, cursor, 9, .86, flash, flare * .93);
      if (far > .36) {
        const breakY = cursor + fracture * (b - .36) * (15 + 17 * q);
        const cx = center + fracture * (a - .5) * 17;
        flare *= ease((s.depth - breakY - 3.8) / 6);
        s.block(cx - .57, breakY - 2, 1.22, 2.4 + 3.2 * r, pool, flare * .92);
        s.block(cx - 1.46, breakY, 2.7, .77, mint, flare);
        s.light(cx, breakY, 2.9, flash, flare * .98);
        if (far > .73) s.block(cx + 3, breakY - 4, 1.1, 2 + b * 3, plasma, flare * .69);
      }
    }
    if (u > .285 && b > .73) {
      const skip = ease((u - .285 - .08 * a) / .577), trail = skip * (1 - skip) * 4;
      const yy = cursor + skip * (9 + (23 + 32 * r) * q), xx = center + skip * (r - .5) * 33;
      const power = show * vivid * q * trail * ease((s.depth - yy - 4) / 6);
      s.block(xx - .58, yy - trail * 10, 1.09, trail * 10, plasma, power * .54);
      s.light(xx, yy, 5.36, mint, power * .57);
      code(s, xx, yy, k + 137, mint, power, 1.01, .5 * fracture, palette);
    }
    const rows = 1 + floor((reach + 7) / rowPitch);
    for (let j = -1; j <= rows; j++) {
      const salt = k + (j - frame) * 137, home = 3.4 + rowPitch * (j + advance * (1 - sync));
      const rel = reach - home;
      const visible = ease((rel + 8.2) / 8.4) * (1 - .75 * ease((rel - 1) / 25));
      const lead = ease(1 - abs(rel - 2) / 9.7);
      const front = ease(1 - abs(home - cursor) / 11) * lane;
      const burn = 1 - ease((cursor - home + 8 * drift) / (13 + 9 * far)) * min(1, scan * 1.69);
      const intensity = vivid * bright * visible * burn;
      if (intensity < .006) continue;
      const local = rand(salt + 12);
      const y = home + lift * (.71 + .29 * local) + fracture * front * (b - .5) * 19;
      if (y < -7 || y > s.depth) continue;
      const tear = fault * ease((local - .32) / .6), px = center + tear * .9 + drift * (local - .5) * 13;
      const alpha = intensity * ease((s.depth - y - 1.2) / 9) * (.79 + .21 * local);
      if (alpha < .02) continue;
      const tip = max(lead, front);
      const color = tip > .73 ? flash : (r > .73 || front > .48) ? plasma : rel > 14 ? green : mint;
      if (tip > .17 || front > .11) {
        s.light(px, y, 5.9 + tip * 2.12, r > .7 ? plasma : green, alpha * (.18 + .46 * tip));
        if (tip > .49) s.block(px - .5, y - 5.3, 1, 4, plasma, tip * alpha * .52);
      }
      code(s, px, y, salt, color, alpha * (1 + .35 * tip + .43 * pop), max(.94 / s.scale, step), tear, palette);
    }
  }

  function matrix(c, length, room, edge, q, t, beat, u, light, show) {
    const heat = ease((q - .082) / .87), span = 17 + ease((q - .07) / .605) * (length * .5 + 12);
    const visible = show * (1 - ease((u - .68) / .29)) * (edge === 2 ? 1 : ease((q - .11) / .27));
    if (visible < .002) return;
    const half = Math.ceil(min(length * .5, span) / pitch), s = strip(c, length, room, edge, u);
    for (let i = -half; i <= half; i++) {
      const x = length * .5 + i * pitch;
      const a = visible * ease((span - abs(i * pitch)) / 14) * ease(min(x, length - x) / 11);
      if (a > .002) column(s, edge, i, x, a, heat, t, q, beat, u, light ? daylight : phosphor);
    }
    s.peel(edge, q, t, u);
    s.present(c);
  }

  const caret = {
    shade : "#005243", tint : "#34f5a3", straight : true,
    mark(c, x, y, angle, r, a, light) {
      if (r > 1.7) symbol(c, x, y, r * .83, 32, light ? "#058158" : "#81ffdb", a);
      else {
        c.globalAlpha = min(1, a);
        c.fillStyle = light ? "#04805b" : "#8bfbd0";
        c.fillRect(floor(x - r), floor(y - r), max(1, 2 * r), max(1, 2 * r));
      }
    }
  };
  Wisp.themes.glitch = {caret, ink : glitch, rim : matrix};
})();
