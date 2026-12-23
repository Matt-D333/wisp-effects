// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
(() => {
  "use strict";
  const {abs, min, max, floor, round, sin, cos, PI} = Math;
  const {ease, unit, rand, dot, glow, curve, line} = Wisp.ink;
  const {strip} = Wisp;
  const tau = 2 * PI;

  // Thin curved petals, with a rolled lip and a different wash on each
  // face. The same brush also supports the optional landscape generator.
  const washes = [
    [ "#8e2145", "#f56890", "#ffcddb" ], [ "#b83a46", "#ff8778", "#ffebcf" ],
    [ "#9c305b", "#fa9dc4", "#ffeef5" ], [ "#284b44", "#76a16c", "#dff1ac" ]
  ];
  function petal(c, x, y, l, w, angle, a, light, leaf = false, curl = .15, gleam = .45, tone = 0) {
    if (a < .008 || l < .24 || w < .08) return;
    c.save();
    c.translate(x, y);
    c.rotate(angle);
    const bend = w * curl, lip = bend * .72;
    const high = w * (1.15 + .21 * gleam), low = w * (.91 + .18 * curl);
    const [base, mid, rim] = washes[leaf ? 3 : tone];
    c.beginPath();
    c.moveTo(0, 0);
    if (leaf) {
      c.bezierCurveTo(.19 * l, bend - high, .57 * l, bend - 1.11 * high, l, lip);
      c.bezierCurveTo(.66 * l, bend + .72 * low, .32 * l, bend + low, 0, 0);
    } else {
      c.bezierCurveTo(.25 * l, -w * .31, .59 * l, bend - 1.19 * high, .89 * l, lip - .78 * high);
      c.bezierCurveTo(1.12 * l, lip - .51 * high, .98 * l, lip - .2 * w, .874 * l, lip - .07 * w);
      c.bezierCurveTo(.97 * l, lip + .025 * w, 1.09 * l, lip + .39 * w, .92 * l, lip + .76 * low);
      c.bezierCurveTo(.68 * l, bend + 1.52 * low, .24 * l, bend + .12 * low, 0, 0);
    }
    c.closePath();
    if (l > 5.4 || light) {
      c.strokeStyle = leaf ? "#1a3931" : "#721637";
      c.globalAlpha = a * (light ? .57 : .35);
      c.lineWidth = min(1.1, w * .48);
      c.stroke();
    }
    const wash = c.createLinearGradient(-.05, -.1 * w, l * 1.12, w * .13 + lip);
    wash.addColorStop(0, base);
    if (l > 4) wash.addColorStop(.395 - .12 * gleam, mid);
    wash.addColorStop(1, rim);
    c.fillStyle = wash;
    c.globalAlpha = unit(a);
    c.fill();
    if (l > 2.7 && w > .62) {
      const edge = leaf ? "#d5f0b1" : "#fff8e7", trace = max(.3, .084 * w);
      curve(c, 0, 0, .27 * l, .12 * bend, .51 * l, bend, .84 * l, lip - .052 * w, trace, edge, .62 * a);
      if (l > 5.4) {
        curve(c, .11 * l, 0, .37 * l, bend - .28 * w, .78 * l, lip - .91 * w, .91 * l, lip - .43 * w,
              .27 * w, edge, (.13 + .22 * gleam) * a);
        curve(c, .08 * l, 0, .4 * l, bend + .32 * w, .65 * l, lip + .52 * w, .86 * l, lip + .48 * w,
              trace, base, .41 * a);
        if (!leaf) {
          curve(c, .39 * l, bend - .46 * w, .66 * l, lip - high, .86 * l, lip - high, .98 * l,
                lip - .45 * w, trace, edge, (.39 + .46 * gleam) * a);
          curve(c, .12 * l, 0, .46 * l, bend + .19 * w, .58 * l, lip + .69 * w, .8 * l,
                lip + .71 * w, trace, edge, .55 * a);
        }
      }
    }
    c.restore();
  }
  function grain(c, x, y, r, a, light) {
    if (a < .014) return;
    glow(c, x, y, r * 3.6, "#ffcd63", .46 * a);
    dot(c, x, y + r * .37, .96 * r, "#ac512d", .85 * a);
    dot(c, x, y, .82 * r, light ? "#ee8f2b" : "#ffcd63", a);
    dot(c, x - r * .22, y - r * .25, .42 * r, "#fffee5", .96 * a);
  }
  function blossom(c, p, u, a, _rise, light) {
    const {x, y, w, h, salt, back} = p;
    const rise = ease(u / .87), open = back ? 1 - ease((u - .064) / .74) : ease((u + .064) / .53);
    const s = h / 23, px = x + w * (back ? .26 : .51), py = y + .37 * h;
    const wind = sin(salt * 3.6 + u * 4.1), lift = h * rise;
    if (!back) {
      const left = px - w * (.12 + .87 * ease(u / .39)), spring = s * (1.13 + 1.18 * wind);
      curve(c, left, py + s, px - w * .56, py + spring, px + w * .05, py + spring, px, py - 2 * s,
            1.43 * s, "#376856", .86 * a);
      curve(c, left, py + .79 * s, px - w * .56, py + spring, px + w * .05, py + spring, px, py - 2 * s,
            .56 * s, "#e5f8b1", .92 * a);
      glow(c, px, py, h * .39, "#f37496", .42 * a);
      const leaf = h * .31 * open;
      petal(c, px - .16 * w, py, leaf, .26 * leaf, -2.79 - .23 * wind, .88 * a, light, true, -.4, .77);
    } else {
      const trace = a * (1 - ease((u - .14) / .48)), dx = h * (.28 + rise * .18);
      glow(c, px, py - .12 * h, h * .49, "#f37496", .39 * trace);
      curve(c, px - dx, py, px, py + 2.6 * s, px + 4 * s, py - 1.41 * s, px + dx,
            py - lift * .42, 1.23 * s, "#a12a56", .79 * trace);
      curve(c, px - dx, py, px, py + 2.2 * s, px + 4 * s, py - 1.78 * s, px + dx,
            py - lift * .42, .52 * s, "#ffcd63", .83 * trace);
      grain(c, px + dx * (1 - 2.96 * rise), py, s * 1.13, trace, light);
    }
    for (let j = 0; j < (back ? 5 : 3); j++) {
      const k = salt + 113 * j, r = rand(k), v = rand(k + 4);
      const t = back ? 1 - ease((u - .12 * r) / .8) : open;
      const turn = back ? -1.62 + (j - 2) * .73 * t + (r - .48) * 9.8 * rise :
                          -.98 + .26 * wind + (j - 1) * .86 * open;
      const dx = back ? .61 * lift * sin(4.73 * rise + j * 2.33) : .122 * lift;
      const xx = px + dx + (back ? lift * (v - .53) * 1.14 : 0);
      const yy = py - (back ? lift * (.72 + 1.15 * r) : .28 * lift);
      const size = h * (.18 + .22 * r) * (.78 + .22 * open);
      const face = back ? .18 + .82 * Math.abs(cos(6.6 * rise + r * 2.2)) : .41 + .59 * t;
      const width = size * (.27 + .14 * v) * face;
      line(c, xx, yy, xx + .81 * size * cos(turn), yy + .81 * size * sin(turn), 1.51 * width,
           "#a12a56", .57 * a);
      petal(c, xx, yy, size, width, turn, a, light, false, .58 * wind + .09, r, j % 3);
      if (j === 0 || j === 2) {
        const dx = h * (.059 + .15 * v) * cos(turn), dy = h * (.13 + .16 * r) * rise;
        grain(c, xx + dx, yy - dy, (back ? 1.06 : .91) * s, a * t, light);
      }
    }
    if (!back) grain(c, px, py - s, .92 * s, a, light);
  }

  // Comb a changing sliver of light across each petal. Projecting onto
  // the midrib gives the same curled lip and the same narrow side view
  // as Blossom.Blade. All colour tables together occupy a few KiB.
  function wash(shadow, body, light, rim) {
    const ramp = new Uint32Array(256), stops = [shadow, body, light, rim];
    for (let i = 0; i < 256; i++) {
      const section = min(2, floor(i / 85)), f = i / 85 - section;
      for (let shift = 0; shift <= 16; shift += 8) {
        const a = (stops[section] >>> shift) & 255, b = (stops[section + 1] >>> shift) & 255;
        ramp[i] |= round(a + (b - a) * f) << shift;
      }
    }
    return ramp;
  }
  const nightGarden = {
    blush : wash(0x8a234e, 0xe05583, 0xffacc5, 0xfff6ed),
    apricot : wash(0xac334d, 0xf3777c, 0xffccc5, 0xfff9df),
    magnolia : wash(0x8b295f, 0xdf6fa5, 0xffd3dd, 0xfffaef),
    leaf : wash(0x243b40, 0x426f57, 0x8fb474, 0xe1e9ab)
  };
  const dayGarden = {
    blush : wash(0x772045, 0xc9365e, 0xff82a6, 0xffe0df),
    apricot : wash(0x912343, 0xe6545c, 0xffa997, 0xffe0c7),
    magnolia : wash(0x681946, 0xc04789, 0xf99ec3, 0xffe5eb),
    leaf : wash(0x1e3940, 0x36664c, 0x729a56, 0xc6de88)
  };

  function blade(s, x, y, angle, length, width, bend, gleam, ramp, a) {
    if (a < .012 || length < .36 || width < .09) return;
    const leaf = ramp === s.garden.leaf;
    const sn = sin(angle), cs = cos(angle);
    const x0 = x * s.scale - .5, y0 = y * s.scale - .5;
    const l = length * s.scale, w = width * s.scale, x1 = x0 + cs * l, y1 = y0 + sn * l;
    const pad = w * (1.23 + abs(bend)) + .7;
    const left = max(0, floor(min(x0, x1) - pad)), right = min(s.width - 1, floor(max(x0, x1) + pad));
    const top = max(0, floor(min(y0, y1) - pad)), bottom = min(s.height - 1, floor(max(y0, y1) + pad));
    const inv = 1 / l, perp = 1 / w, tone = leaf ? 13 : 23, bias = .37 + gleam * .17;
    for (let row = top; row <= bottom; row++) {
      let k = row * s.width + left;
      let d = (left - x0) * cs + (row - y0) * sn, cross = (row - y0) * cs - (left - x0) * sn;
      for (let i = left; i <= right; i++, k++, d += cs, cross -= sn) {
        if (d < -.48 || d > l + .48) continue;
        const t = unit(d * inv), hull = 4 * t * (1 - t);
        const n = cross - w * bend * (t * (2 - t * 1.36));
        const half = leaf ? w * hull * (1.18 - .49 * t) : w * Math.sqrt(hull) * (.39 + t * 1.02);
        let rim = half - abs(n);
        if (rim < -.5) continue;
        const v = n * perp;
        if (!leaf && t > .72) {
          const split = 1 - unit(abs(v + .045) * 3.3);
          rim = min(rim, l * (1 - t - .14 * split));
        }
        const cover = unit(rim + .53);
        if (cover < .004) continue;
        const light = v + bend * .39 * t - bias;
        const fold = 1 - unit(5.7 * light * light), ridge = unit(.72 - abs(n));
        let shade = leaf ? 45 + 90 * t + (v > .02 ? 50 : 0) + 54 * ridge + 22 * fold :
                           16 + 167 * t + 25 * v + 53 * fold + 19 * gleam - 33 * ridge;
        if (rim < .89) shade += v < 0 ? -tone : tone;
        const tint = ramp[max(0, min(255, floor(shade)))];
        s.blend(k, tint, a * cover * (leaf ? 239 : 248));
      }
    }
  }

  function bud(s, x, y, angle, size, a) {
    const w = size * .37;
    blade(s, x, y, angle - .28, size * .85, w, .22, .4, s.garden.blush, a);
    blade(s, x, y, angle + .24, size, w, -.26, .9, s.garden.magnolia, a * .94);
    s.light(x, y, 1.43, 0x376856, a * .98);
  }

  function bloom(s, stem, wind, direction, q, t, u) {
    const {x, y, key, angle, radius, ripe, age, a} = stem;
    if (a < .007) return;
    const gust = ease((u - .028 - .087 * age) / .16), turn = ease((u - .157 - .109 * age) / .604);
    const open = ripe + (1 - ripe) * gust;
    const kick = ease((u - .048 - .096 * age) / .126) * (1 - ease((u - .184 - .10 * age) / .189));
    const pulse = kick * (.26 + .74 * q);
    const r = radius * (.65 + .35 * open) * (1 + (.17 + .29 * pulse) * gust * (1 - turn));
    const head = a * (1 - ease((u - .164 - .087 * age) / .256));
    const fade = a * (1 - ease((u - .54) / .441));
    const tilt = rand(key + 57), view = .39 + .61 * tilt, yaw = .68 * sin(key) + wind;
    const sx = cos(yaw), sy = sin(yaw);
    const pigment = rand(key + 11) < .31 ? s.garden.apricot :
                    tilt > .60           ? s.garden.blush : s.garden.magnolia;
    const shine = .5 + .5 * sin(t * .87 + key * .04 + turn * 6);
    if (open < .12) bud(s, x, y, angle, r, head * (1 - ease(open / .12)));
    const strength = fade * ease(open / .12);
    if (strength <= .004) return;
    s.light(x, y, r * (1.56 + .26 * pulse), 0xf37496, (.225 + .28 * pulse) * head);

    // Petals leave their own stems at slightly different times. Their
    // shaded sides turn in and out of view as the gust rolls them away.
    const travel = .44 + .56 * q, inward = min(travel, max(0, s.depth - y - 8) / 96);
    const count = tilt > .76 ? 6 : 5;
    for (let i = 0; i < count; i++) {
      const id = key + 213 * i, p = rand(id + 2), b = rand(id + 9);
      const radial = (i - (count - 1) * .5) * tau / count + .28 * (b - .5);
      const base = angle + radial * open;
      const across = cos(base - yaw), along = sin(base - yaw) * view;
      const lean = Math.sqrt(across * across + along * along);
      const angleInView = Math.atan2(across * sy + along * sx, across * sx - along * sy);
      const flight = ease((u - .098 - .138 * age - .151 * p) / (.53 + .087 * b));
      const distance = travel * flight, sweep = distance * (19 + 61 * b);
      const eddy = flight * 6.6 + p * tau;
      const px = x + direction * (sweep + distance * (14 * sin(eddy) - 4));
      const py = y + inward * flight * (14 + 52 * b + 17 * sin(eddy + 1.7) + 23 * flight * flight);
      const l = r * (.79 + .29 * b) * (.36 + .64 * lean) * (1 + flight * (.17 + .24 * tilt));
      const side = .12 + .88 * abs(cos(flight * (4.9 + 5 * b)));
      const w = r * (.34 + .127 * p) * side;
      const roll = angleInView + flight * (3.8 + 4 * p) * (i % 2 === 0 ? 1 : -1);
      const face = shine * .51 + .49 * cos(eddy + angleInView);
      const edge = py + max(0, sin(roll) * l) + w * 1.32;
      const opacity = strength * ease((s.depth - edge - .5) / 4.6);
      blade(s, px, py, roll, l, w, (b - .42) * .86, face, pigment, opacity);
    }
    if (turn > 0 && r > 5.4) {
      const pollen = fade * ease(turn / .17) * (1 - ease((turn - .52) / .46));
      for (let j = 0; j < 2; j++) {
        const v = rand(key + 11 * j + 75), spin = turn * 8.4 + v * tau;
        const xx = x + direction * turn * (35 + 66 * v + 11 * cos(spin));
        const yy = y + turn * (31 + 31 * v + 17 * sin(spin));
        const lum = pollen * ease((s.depth - yy - 1) / 6), trace = turn * (1 - turn) * .21;
        const tx = xx - direction * trace * (35 + 66 * v + 11 * cos(spin) - 92.4 * turn * sin(spin));
        const ty = yy - trace * (31 + 31 * v + 17 * sin(spin) + 142.8 * turn * cos(spin));
        s.line(tx, ty, xx, yy, .64, 0xffb7cc, .73 * lum);
        s.light(xx, yy, 3.7, 0xffcd63, .48 * lum);
        s.light(xx, yy, 1.19, 0xfff1e8, 1.7 * lum);
      }
    }
    if (head < .012) return;
    s.light(x, y, .47 * r, 0xa12a56, head);
    s.light(x, y, .26 * r, 0xac512d, head);
    for (let j = 0; j < (r < 5 ? 3 : 6); j++) {
      const theta = angle + tau * (j * .186 + rand(key + j) * .062);
      const length = r * (.18 + .26 * rand(key + j * 21 + 9)) * open * (1 + .85 * pulse);
      const px = x + cos(theta) * length, py = y + sin(theta) * length * view;
      s.line(x, y, px, py, .55, 0xfff1e8, .94 * head);
      s.light(px, py, .72 + rand(j + key) * .41, 0xffcd63, 1.73 * head);
      if (pulse > .012) {
        s.light(px, py, 2.73, 0xffcd63, .72 * pulse * head);
        s.light(px, py, 1.12, 0xfff1e8, pulse * head);
      }
    }
    s.light(x, y, 1.21, 0xfff1e8, head * 1.12);
  }

  function barkHeight(x, t) {
    return 5.4 + 2.33 * sin(x * .031 + t * .23) + 1.6 * sin(x * .063 - .58);
  }
  function bark(s, x, y, xx, yy, weight, a) {
    s.line(x, y, xx, yy, weight + .58, 0x59303e, a);
    s.line(x, y + .52, xx, yy + .52, weight * .60 + .19, 0xbf7961, a * .91);
  }

  // Lay down wood first, then draw flowers in order. Reuse the stem
  // positions so a full garden does not allocate a new list every frame.
  const stems = [];
  function shoot(s, key, x0, origin, sign, t, height, side, show, age, at, q, u) {
    const sway = sin(t * 1.13 + key * .08) * 1.36 + sin(t * .54 + origin * .014) * 1.72;
    const spring = ease((u - .023 - .073 * age) / .212) * (1 - ease((u - .25) / .37));
    const lean = sway + side * 6 * spring;
    let reach = 11 + (49 + 35 * rand(key + 2)) * ease((q - .054 - .21 * rand(key + 3)) / .44);
    reach = min(reach, max(8, s.length * .5 - origin + 7));
    const h0 = barkHeight(x0, t);
    let lastX = x0, lastY = h0;
    const season = rand(key + 88), delay = ease((q - .165 - .16 * season) / .33);
    const growth = ease((q - .079) / .37), wood = show * (1 - ease((u - .195) / .384));
    const slant = (rand(key + 73) - .45) * 11, count = rand(key + 31) > .29 ? 4 : 3;
    for (let j = 1; j <= 15; j++) {
      const f = j / 15;
      const x = x0 + sign * reach * (f + .056 * sin(5 * f * season) + .029 * sin(8 * f)) + lean * f * f;
      const y = h0 + height * f * (1.72 - .87 * f) + slant * sin(6.65 * f) * f +
          spring * f * 2.8 + sin(6.8 * f + season * 3.8) * 5.5 * delay * f;
      if (wood > .005) bark(s, lastX, lastY, x, y, 1.26 - 1.02 * f, wood);
      lastX = x;
      lastY = y;
      if (j !== 4 && j !== 8 && j !== 12 && j !== 15) continue;
      const id = key + j * 123, p = rand(id + 1), r = rand(id + 5);
      const tilt = (j === 4 ? 1.98 : j === 8 ? -.67 : j === 12 ? 1.68 : .56) + 1.42 * (r - .5) + .063 * lean;
      const angle = sign === 1 ? tilt : PI - tilt;
      const radius = (5.17 + 4.96 * p) * (j === 12 ? .71 : j === 15 ? 1.04 : .96) * (.63 + .41 * growth);
      const stem = (5.2 + 9.2 * r) * (.38 + .62 * growth);
      const tipX = x + cos(angle) * stem + lean * .16 * f;
      const tipY = min(48, max(radius + .8, y + sin(angle) * stem));
      const midX = (tipX + x) * .5 - sign * 2.1, midY = (tipY + y) * .5 + .8;
      let ready = ease((q - .07 - .17 * f) / .26);
      if (j === 15) ready = .75 + .25 * ready;
      if (wood > .005) {
        s.line(x, y, midX, midY, .94, 0x59303e, wood);
        s.line(midX, midY, tipX, tipY, .91, 0xbf7961, wood);
        s.light(tipX, tipY, 1.57, 0x376856, wood);
        const leaf = s.garden.leaf;
        const leafAngle = angle + sign * (j === 4 ? -1.74 : 1.33) + lean * .061;
        const luster = .54 + .44 * sin(t * .85 + f * 7 + id), weight = wood * (.66 + .34 * growth);
        blade(s, x, y, leafAngle, 6.7 + 6.3 * p, 1.53 + 1.02 * r, sign * .4, luster, leaf, weight);
        if (j === 4 || j === 12) {
          const ax = x - sign * (6 + 12 * season) * growth;
          const ay = y + (j === 4 ? -1 : 1) * (3.7 + 2.4 * season) * growth;
          s.line(x, y, ax, ay, .88, 0x77b486, weight * growth);
          blade(s, ax, ay, angle - sign * .62, 6.4 + 4 * r, 2.26, -sign * .56, 1 - luster, leaf, weight * growth);
          if (j === 4 || r < .42) bud(s, ax, ay, angle + sign * .69, 3.98 + 2.1 * p, weight * growth);
        }
        if (j !== 15 && growth > .015) {
          const a = wood * growth;
          blade(s, midX, midY, angle - sign * .92, 5.7 + 2 * r, 1.34, -sign * .4, 1 - luster, leaf, a * .81);
          const ax = x + sign * (6.2 + 7 * r), ay = y + (j === 12 ? -1 : 1) * (5.4 + 3 * p);
          s.line(x, y, ax, ay, .57, 0x77b486, .91 * a);
          if (j === 8 || p > .46) bud(s, ax, ay, sign > 0 ? .8 : 2.35, 3.54 + 1.6 * p, a);
          else blade(s, ax, ay, leafAngle + sign * .88, 6.9, 1.8, .21, luster, leaf, a);
        }
      }
      if (count === 3 && j === 8) {
        if (wood > .01) bud(s, tipX, tipY, angle, 4.2, wood);
        continue;
      }
      if (ready < .01) continue;
      let ripe = ease((q - .243 - .505 * rand(id + 19) - .086 * f) / .24);
      if (j === 8 && r > .5) ripe *= .26;
      const head = stems[at] || (stems[at] = {});
      head.x = tipX;
      head.y = tipY;
      head.key = id;
      head.angle = angle + .136 * lean;
      head.radius = radius;
      head.ripe = ripe;
      head.age = age;
      head.a = ready * show;
      at++;
    }
    return at;
  }

  function orchard(c, length, room, edge, q, t, beat, u, light, show) {
    show *= edge === 2 ? 1 : ease((q - .13) / .26);
    if (show < .002) return;
    const s = strip(c, length, room, edge, u);
    s.garden = light ? dayGarden : nightGarden;
    const level = ease((q - .06) / .82), half = length * .5;
    const fill = 16 + (half + 28) * ease((q - .065) / .646);
    const breeze = sin(t * .88) * .13, side = edge >= 2 ? -1 : 1;
    const vertical = edge % 2 === 1, spacing = 108;
    const count = 1 + floor(half / spacing);
    let at = 0;
    for (let branch = 0; branch < 2; branch++) {
      const sign = branch === 0 ? 1 : -1, start = branch === 0 ? 0 : length;
      const end = show * (1 - ease((u - .218) / .394)), endX = min(half + 10, fill);
      let lastX = start, lastY = barkHeight(start, t);
      for (let x = 0; x < endX && end > .002; x += 5) {
        const z = min(endX, x + 5), px = start + sign * z, py = barkHeight(px, t);
        const alpha = end * (vertical ? ease(z / 21) : 1) * ease((endX - z) / 18);
        const width = 1.22 - (z / (half + 1)) * .75 + .21 * sin(px * .054);
        bark(s, lastX, lastY, px, py, width, alpha);
        lastX = px;
        lastY = py;
      }
      for (let j = 0; j < count; j++) {
        const key = (branch * 2907 + j * 1479 + edge * 857) * 13;
        const b = rand(key), r = rand(key + 1);
        const origin = spacing * j + 4 + (j === 0 ? 10 : 47) * b + (vertical ? 9 : 0);
        const appear = ease((fill - origin + 20) / 42) * ease((half + 5 - origin) / 32);
        if (appear < .003) continue;
        const x0 = start + sign * origin;
        const h = 2 + (13 + 19 * r) * (.43 + .57 * level) * (.27 + .73 * ease((q - .078) / .42));
        const age = .69 * origin / half + .31 * b;
        at = shoot(s, key, x0, origin, sign, t, h, side, show * appear, age, at, q, u);
      }
    }
    for (let i = 0; i < at; i++) bloom(s, stems[i], breeze, side, q, t, u);
    s.peel(edge, q, t, u);
    s.present(c);
  }

  const caret = {
    shade : "#9c305b", tint : "#ff87a2",
    mark(c, x, y, angle, r, a, light) {
      petal(c, x, y, r * 3, r * 1.4, angle + .44, a, light);
    }
  };
  Wisp.themes.blossom = {caret, ink : blossom, rim : orchard, petal};
})();
