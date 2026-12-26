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
  function pigment(s, key) {
    const f = rand(key), g = s.garden;
    return f < .17 ? g.orchid : f < .41 ? g.apricot : f < .66 ? g.blush : g.magnolia;
  }

  function mote(s, x, y, r, a) {
    if (a <= .01) return;
    if (r > 1.02)
      s.light(x, y, 3.81 * r, 0xffcd63, .32 * a);
    s.light(x, y + .28, r * 1.4, 0xac512d, .86 * a);
    s.light(x, y, r * 1.14, 0xffcd63, a);
    s.light(x - r * .15, y - r * .14, r * .75, 0xfffeec, a);
  }

  function dew(s, x, y, r, a) {
    if (a < .01 || r <= .1) return;
    s.light(x, y, r * 1.26, 0xf37496, .21 * a);
    s.line(x - r, y + .23 * r, x + r, y - .23 * r, .48, 0xffcd63, .83 * a);
    s.line(x - .16 * r, y - .61 * r, x + .16 * r, y + .61 * r, .57, 0xfff1e8, .77 * a);
    mote(s, x, y, r * .23 + .37, a);
  }

  function flutter(s, x, y, length, angle, tilt, dye, a) {
    if (a < .007 || length < .26) return;
    const roll = sin(tilt);
    const face = abs(.93 * cos(tilt) + .07 * sin(2.3 * tilt));
    const l = length * (.84 + .16 * cos(tilt * .71));
    const width = length * (.08 + (dye === s.garden.leaf ? .16 : .33) * face);
    const cs = cos(angle), sn = sin(angle);
    const px = x - cs * .49 * l, py = y - sn * .49 * l;
    const shine = .49 + .48 * sin(tilt + .71);
    const bend = .56 * roll;
    blade(s, px, py, angle, l, width, bend, shine, dye, a);
    if (length > 6) {
      const dot = width * (.57 * roll - .33);
      const nearX = px + l * .75 * cs - sn * dot;
      const nearY = py + l * .75 * sn + cs * dot;
      const catchLight = a * ease((face - .24) / .67) * shine;
      s.light(nearX, nearY, .064 * l + .36, 0xfff1e8, .95 * catchLight);
      s.light(nearX - .81 * cs, nearY - .81 * sn, .037 * l, 0xfff1e8, catchLight);
    }
  }

  // Keep the flower on the baseline and let the smaller anthers open last.
  function unfurl(s, x, y, key, u, a) {
    const growth = ease((u + .027) / .32), open = ease((u - .042) / .418);
    const wind = sin(key * 2.41 + 4.1 * u);
    const tip = -.92 + .29 * wind;
    const head = x + 3.82 * growth, top = y - (.27 + 1.81 * open);
    const ink = a * (1 - ease((u - .32) / .68));
    const back = 11.3 * growth;
    let px = head - back, py = y - .14 * wind;
    for (let i = 1; i <= 11; i++) {
      const t = i / 11;
      const xx = head - back * (1 - t);
      const yy = y + sin(t * PI) * (.67 + wind * .69) + (top - y) * t * t * t;
      s.line(px, py, xx, yy, 1.38 - .53 * t, 0x376856, ink * .88);
      s.line(px, py - .13, xx, yy - .13, .52, 0xe5f8b1, ink * .87);
      px = xx;
      py = yy;
    }
    const len = (3.14 + 4.83 * growth);
    blade(s, head - 1, top + .36, 2.8 - .2 * wind, len * .87, .21 * len,
       .46, .69, s.garden.leaf, ink);
    blade(s, head, top, .48 + .31 * wind, len * .83, .22 * len,
       -.49, .86, s.garden.leaf, ink);
    s.light(head, top, 9.31, 0xf37496, .43 * ink);
    const wash = pigment(s, key + 72);
    for (let j = 0; j < 5; j++) {
      const id = key + j * 97;
      const d = rand(id + 5);
      const angle = tip + (j - 2) * (.34 + open * .79) + (d - .5) * .29;
      const l = (2.27 + 4.2 * growth) * (.77 + .34 * d);
      const face = (.72 + .28 * open) * (.91 + .09 * sin(j * 6 + wind));
      const roll = (rand(id + 3) - .53) * 1.1;
      blade(s, head, top, angle, l, .45 * l * face, roll, .67 + .26 * wind,
         j === 2 ? s.garden.magnolia : j === 4 ? s.garden.blush : wash, ink);
      const r = (1.71 + 1.47 * d) * ease((u - .097) / .31);
      const mx = head + cos(angle + .37) * r, my = top + sin(angle + .37) * r;
      s.line(head, top, mx, my, .39, 0xfff1e8, ink);
      mote(s, mx, my, .68 + .17 * d, ink);
    }
    dew(s, head, top, (2.3 + 2.67 * sin(growth * PI * .63)), ink);
    const gust = ease((u - .092) / .84);
    const drift = a * ease((u - .084) / .21) * (1 - ease((u - .53) / .47));
    for (let i = 0; i < 9; i++) {
      const v = rand(key + i * 31);
      const theta = -2.94 + 2.83 * v;
      const dx = cos(theta) * (4.13 + 7.9 * gust);
      const flight = (4.3 + 6.43 * rand(key - i)) * gust;
      const dy = sin(theta) * (2 + flight) - (4 + 6.2 * rand(key + i * 3)) * gust;
      const xx = head + dx + 3 * wind * gust, yy = top + dy;
      if (i === 1)
        flutter(s, xx, yy, 4.32, theta + 4 * gust, theta - gust * 5.1, s.garden.apricot, drift);
      else if (i === 5)
        dew(s, xx, yy, 2.81, drift);
      else
        mote(s, xx, yy, .52 + .47 * v, drift);
    }
  }

  function scatter(s, x, y, width, key, u, a) {
    const turn = rand(key + 51) < .5 ? -1 : 1;
    const rise = 1 - (1 - u) * (1 - u);
    const ink = a * (1 - ease((u - .42) / .58));
    const line = a * (1 - ease((u - .11) / .41));
    const length = (width * .44 + 4.32);
    let px = x - length * turn, py = y + 7.51;
    for (let j = 1; j <= 13; j++) {
      const z = j / 13;
      const xx = x + (z * 2 - 1) * turn * length;
      const yy = y + 7.51 + sin(z * PI) * 1.3 - z * z * 8.7 * rise;
      s.line(px, py, xx, yy, 1.54, 0xa12a56, .81 * line);
      s.line(px, py - .28, xx, yy - .28, .68, 0xffcd63, line);
      px = xx;
      py = yy;
    }
    s.light(x, y + 1.18, 10.3, 0xf37496, .47 * line);
    dew(s, x + (.73 - rise) * turn * width, y + 5.4 - 3 * rise, 5.7, line);
    const count = 27;
    for (let i = count - 1; i >= 0; i--) {
      const id = key + 73 * i;
      const speed = rand(id), v = rand(id + 3);
      const t = unit((u - .118 * v) / (.95 - .11 * v));
      const swing = t * (.53 + .47 * (2 - t));
      const angle = 6.7 * t + i * 2.39 + key;
      const wave = sin(angle);
      const r = (6.43 + 14.3 * v);
      const fan = (i % 2 === 0 ? -1 : 1) * sin(t * 3.58);
      const wx = r * (.44 * wave + .67 * sin(angle * .43 + v));
      const outflow = (5.39 + 4.22 * v) * fan;
      const start = (speed - .5) * .78 * width;
      const xx = x + start * (1 - t) + turn * ((wx + 2.3) * swing + outflow);
      const h = (21 + 23 * speed + (i > 7 ? 7 : 0));
      const yy = y + (v - .44) * 14 + 2 * cos(angle) - h * t;
      const visible = ink * (1 - ease((t - .65) / .35));
      if (i < 8) {
        const size = (5.21 + v * 4.47) * (1 - .27 * t);
        const spin = (5.2 + v * 3.76) * t * (i % 2 === 0 ? -1 : 1);
        if (i % 2 === 0) {
          const dx = r * .39 * t * cos(angle);
          s.line(xx, yy, xx - dx, yy + t * h * .22, .68, 0xf37496, .73 * visible);
        }
        flutter(s, xx, yy, size, spin + i * 1.19, angle - .57 * t,
            i === 6 ? s.garden.leaf : pigment(s, id + 57), visible);
      } else if (i % 8 === 1)
        dew(s, xx, yy, 2.4 + .83 * wave, visible);
      else {
        if (i % 3 === 2) {
          const tail = length * t * (.28 + .51 * v);
          s.line(xx, yy, xx - .46 * tail * wave, yy + tail, .57, 0xa12a56, .47 * visible);
          s.line(xx, yy, xx - .31 * tail * wave, yy + .69 * tail, .47, 0xffcd63, .74 * visible);
        }
        mote(s, xx, yy, .43 + .73 * speed, visible);
      }
    }
  }

  function blossom(s, x, y, width, key, writing, u, amount, light) {
    s.garden = light ? dayGarden : nightGarden;
    const a = amount * ease((u + .06) / .158), w = min(22, width);
    if (writing) unfurl(s, x + .47 * w, y + 7.49, key, u, a);
    else scatter(s, x, y, w, key, u, a);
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
    orchid : wash(0x672550, 0xc55a9f, 0xf6a6dc, 0xfff2f7),
    leaf : wash(0x243b40, 0x426f57, 0x8fb474, 0xe1e9ab)
  };
  const dayGarden = {
    blush : wash(0x772045, 0xc9365e, 0xff82a6, 0xffe0df),
    apricot : wash(0x912343, 0xe6545c, 0xffa997, 0xffe0c7),
    magnolia : wash(0x681946, 0xc04789, 0xf99ec3, 0xffe5eb),
    orchid : wash(0x602049, 0xb63c8e, 0xe17db9, 0xffdbe8),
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
        let half = leaf ? w * hull * (1.18 - .49 * t) : w * Math.sqrt(hull) * (.39 + t * 1.02);
        if (!leaf) half *= 1 + (n < 0 ? -.076 : .076) + (t - .69) * .12;
        let rim = half - abs(n);
        if (rim < -.5) continue;
        const v = n * perp;
        if (!leaf && t > .72) {
          const split = 1 - unit(abs(v + .074) * 4.22);
          rim = min(rim, l * (1 - t - (.057 + .064 * gleam) * split));
        }
        const cover = unit(rim + .53);
        if (cover < .004) continue;
        const light = v + bend * .39 * t - bias;
        const fold = 1 - unit(5.7 * light * light), ridge = unit(.72 - abs(n));
        let shade = leaf ? 45 + 90 * t + (v > .02 ? 50 : 0) + 54 * ridge + 22 * fold :
                           16 + 167 * t + 25 * v + 53 * fold + 19 * gleam - 33 * ridge;
        if (w > 1.45 && !leaf) {
          const vein = abs(v + .069 - bend * t * .34);
          const outer = abs(vein - (t * .93 - .044)), inner = abs(vein - (.56 * t * t + .011));
          const branch = unit(1 - min(outer, inner) * w * 1.91);
          shade += (51 * branch - 17 * ridge) * unit(4.2 * (1 - t));
          shade += 23 * unit(1 - abs(v + .57) * 3.14) * t;
        }
        if (rim < .93) shade += v < 0 ? -tone : tone;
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

  function bloom(s, stem, wind, direction) {
    const {x, y, key, angle, radius, ripe, age : phase, a} = stem;
    if (a < .007) return;
    const u = s.release;
    const gust = ease((u - .016 - .066 * phase) / .123);
    const turn = ease((u - .103 - .091 * phase) / .691);
    const open = ripe + (1 - ripe) * gust;
    const kick = ease((u - .048 - .096 * phase) / .126) * (1 - ease((u - .184 - .10 * phase) / .189));
    const pulse = kick * (.26 + .74 * s.energy);
    const r = radius * (.65 + .35 * open) * (1 + (.17 + .29 * pulse) * gust * (1 - turn));
    const head = a * (1 - ease((u - .164 - .087 * phase) / .256));
    const fade = a * (1 - ease((u - .54) / .441));
    const tilt = rand(key + 57);
    const view = .53 + .47 * tilt;
    const yaw = .68 * sin(key) + wind;
    const sx = cos(yaw), sy = sin(yaw);
    const wash = pigment(s, key + 11);
    const shine = .5 + .5 * sin(s.phase * .87 + key * .04 + turn * 6);
    if (open < .12)
      bud(s, x, y, angle, r, head * (1 - ease(open / .12)));
    const strength = fade * ease(open / .12);
    if (strength <= .004) return;
    const halo = max(0, s.depth - y - .5);
    s.light(x, y, min(halo, r * (1.56 + .26 * pulse)), 0xf37496, (.245 + .32 * pulse) * head);
    if (pulse > .014) {
      s.light(x, y, min(halo, r * 1.72), 0xffcd63, .29 * pulse * head);
      if (tilt > .56)
        dew(s, x, y, r * (1.03 + .47 * pulse), .72 * pulse * head);
    }
    // The foreground petals are shorter in a tilted bloom. Opening,
    // gust and detachment have different delays at every node.
    const travel = (.44 + .56 * s.energy);
    const inward = min(travel, max(0, s.depth - y - 8) / 96);
    const count = tilt > .76 ? 6 : 5;
    for (let i = 0; i < count; i++) {
      const id = key + 213 * i;
      const p = rand(id + 2), b = rand(id + 9);
      const radial = (i - (count - 1) * .5) * tau / count + .28 * (b - .5);
      const baseAngle = angle + radial * open;
      const across = cos(baseAngle - yaw);
      const along = sin(baseAngle - yaw) * view;
      const lean = Math.sqrt(across * across + along * along);
      const petalAngle = Math.atan2(across * sy + along * sx, across * sx - along * sy);
      const flight = ease((u - .071 - .107 * phase - .128 * p) / (.52 + .164 * b));
      const distance = travel * flight;
      const sweep = distance * (18 + 67 * b);
      const eddy = flight * 7.9 + p * tau;
      const drift = sin(eddy), spring = sin(flight * PI);
      const dx = direction * (sweep + distance * (19 * drift - 6) + spring * (p - .53) * 25);
      let dy = inward * flight * (27 + 52 * b + 14 * cos(eddy - .64) + 12 * flight * flight);
      dy += inward * spring * (6 + 8 * p);
      const length = r * (.79 + .29 * b) * (.36 + .64 * lean);
      const shape = 1 + flight * (.17 + .24 * tilt);
      const side = .17 + .83 * abs(cos(flight * (4.9 + 5 * b)));
      const width = r * (.374 + .122 * p) * side;
      const roll = petalAngle + flight * (3.8 + 4 * p) * (i % 2 === 0 ? 1 : -1);
      const face = shine * .51 + .49 * cos(eddy + petalAngle);
      const px = x + dx, py = y + dy;
      const edge = py + max(0, sin(roll) * length * shape) + width * 1.32;
      const opacity = strength * ease((s.depth - edge - .5) / 4.6);
      const curl = (b - .42) * .86 + flight * .37 * drift;
      blade(s, px, py, roll, length * shape, width, curl, face, wash, opacity);
      // The little double flowers are a second whorl, opening
      // slightly later. Their highlights stay attached to the cup.
      if (i % 2 === 0) {
        const fan = head * ease((open - .38) / .52) * ease((radius - 6.4) / 2.8);
        const tiltIn = petalAngle + .52 * open + .17 * wind;
        blade(s, x, y, tiltIn, length * .63, .235 * r, -.74 * curl, .79,
           i === 0 ? s.garden.magnolia : s.garden.blush, fan * .93);
      }
      if (p > .76 && flight > .018) {
        const glow = opacity * spring * side;
        const hop = .68 * length;
        mote(s, px + cos(roll) * hop, py + sin(roll) * hop, 1.13, glow);
      }
    }
    // A few liberated anthers lead the gust. Preserve the same
    // starting position and give the finer grains the faster path.
    if (turn > 0 && r > 5.4) {
      const pollen = fade * ease(turn / .17) * (1 - ease((turn - .52) / .46));
      for (let j = 0; j < 2; j++) {
        const v = rand(key + 11 * j + 75), spin = turn * 8.4 + v * tau;
        const xx = x + direction * turn * (35 + 66 * v + 11 * cos(spin));
        const yy = y + turn * (31 + 31 * v + 17 * sin(spin));
        const lum = pollen * ease((s.depth - yy - 1) / 6);
        const trace = turn * (1 - turn) * .26;
        const tx = xx - direction * trace *
          (35 + 66 * v + 11 * cos(spin) - 92.4 * turn * sin(spin));
        const ty = yy - trace *
          (31 + 31 * v + 17 * sin(spin) + 142.8 * turn * cos(spin));
        s.line(tx, ty, xx, yy, .64, 0xffb7cc, .73 * lum);
        mote(s, xx, yy, 1.13 + .45 * v, lum);
      }
    }
    if (head < .012) return;
    s.light(x, y, .47 * r, 0xa12a56, head);
    s.light(x, y, .26 * r, 0xac512d, head);
    for (let j = 0; j < (r < 5 ? 3 : 6); j++) {
      const theta = angle + tau * (j * .186 + rand(key + j) * .062);
      const len = r * (.18 + .26 * rand(key + j * 21 + 9)) * open * (1 + .85 * pulse);
      const dx = cos(theta) * len, dy = sin(theta) * len * view;
      const px = x + dx, py = y + dy;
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
    s.line(x, y, xx, yy, weight + .86, 0x59303e, a);
    s.line(x, y + .52, xx, yy + .52, weight * .60 + .19, 0xbf7961, a * .91);
    if (weight > .76) {
      const shine = .53 + .34 * cos(x * .139 + .81 * y + .32 * s.phase);
      s.line(x, y + .41, xx, yy + .41, .53, 0xffcd63, a * shine * .63);
    }
  }

  function vine(s, start, sign, t, a) {
    let x = start + sign * 24, y = barkHeight(x, t);
    const root = y, wind = sin(.81 * t + sign * 2 + s.side);
    for (let i = 1; i <= 16; i++) {
      const f = i / 16, v = 1 - f;
      const dx = 6 + 18 * v * v * v - 6 * f * v + (2 + wind) * sin(f * tau);
      const px = start + sign * dx, py = root + (s.rim - root) * f * (.31 + .69 * f);
      // On a short display the release has no
      // extra depth. Let the tip part gently from the side strip.
      const part = ease((s.release - .038) / .141) * ease((f - .52) / .35);
      bark(s, x, y, px, py, 1.24 + .19 * wind * v, a * (1 - part));
      if ((i === 9 && s.rim > 36) || (i === 13 && s.rim >= 49)) {
        const angle = (sign > 0 ? .54 : PI - .54) + .11 * wind;
        const tipX = px + sign * (i === 9 ? 10 : 7), tipY = py + (i === 9 ? 6 : 4);
        s.line(px, py, tipX, tipY, .76, 0x77b486, a);
        blade(s, px, py, angle + sign * .58, 9.8, 1.9, .27 * sign, .7, s.garden.leaf, a);
        blade(s, tipX, tipY, angle - sign, 7.5, 1.76, -.36 * sign, .44, s.garden.leaf, a);
        bud(s, tipX, tipY, angle, i === 9 ? 6 : 4.3, a);
      }
      x = px;
      y = py;
    }
  }

  // Stems are allocated only as the garden grows. During a release
  // every petal follows its own path out of its original bud.
  const stems = [];
  function remember(at, x, y, key, angle, radius, ripe, age, a) {
    const h = stems[at] || (stems[at] = {});
    h.x = x;
    h.y = y;
    h.key = key;
    h.angle = angle;
    h.radius = radius;
    h.ripe = ripe;
    h.age = age;
    h.a = a;
  }

  function spur(s, key, x, y, aim, wind, show, age, at) {
    const growth = ease((s.energy - .25 - .24 * rand(key)) / .38);
    if (growth <= .005 || s.rim < 26)
      return at;
    const u = s.release;
    const wood = show * growth * (1 - ease((u - .16) / .31));
    const sun = rand(key + 3), tilt = rand(key + 21);
    const reach = aim * (18 + 18 * sun) * growth;
    const room = min(1, s.rim / 62);
    const height = 5.1 + 16 * tilt;
    let lastX = x, lastY = y;
    for (let i = 1; i <= 8; i++) {
      const f = i / 8;
      const dx = reach * f + wind * f * f;
      const dy = growth * room * (height * f + (3.1 + sun * 6.31) * sin(f * 3.67));
      const px = x + dx, py = y + dy;
      if (wood > .008) {
        s.line(lastX, lastY, px, py, 1.4 - .62 * f, 0x59303e, .96 * wood);
        s.line(lastX, lastY + .51, px, py + .51, .54, 0xbf7961, .88 * wood);
      }
      lastX = px;
      lastY = py;
      if (i % 2 !== 0) continue;
      const id = key + i * 43;
      const bend = (i % 4 === 0 ? 1 : -1) * (.58 + .87 * rand(id));
      const angle = (aim > 0 ? bend : PI - bend) + .074 * wind;
      const length = (3.1 + 4 * rand(id + 2)) * growth * room;
      const xx = px + cos(angle) * length;
      const yy = py + sin(angle) * length;
      if (wood > .008) {
        s.line(px, py, xx, yy, .81, 0x376856, .84 * wood);
        blade(s, px, py, angle + .76 * aim, 1.26 * length, length * .31,
           .41 * aim, sun, s.garden.leaf, wood);
      }
      if (i === 8 || (i === 2 && sun < .69)) {
        const radius = (3.51 + 2.66 * rand(id + 5)) * growth;
        const opening = ease((growth - .26) / .74) * (.51 + .49 * rand(id + 8));
        remember(at++, xx, yy, id, angle, radius, opening, age, .92 * show * growth);
      } else if (wood > .008)
        bud(s, xx, yy, angle, 3.71 + 1.41 * sun, wood);
    }
    return at;
  }

  function cascade(s, root, clock, a, key, dir) {
    const dawn = rand(key), size = rand(key + 13);
    const grow = ease((s.energy - .26 - .38 * dawn) / .36);
    if (a < .01 || grow < .01) return;
    const u = s.release;
    const wave = ease((u - .103 * dawn) / .24);
    const wood = a * (1 - ease((u - .12) / .38));
    const blossom = a * (1 - ease((u - .24) / .56));
    const h = min(s.rim - 23, 19 + 20 * size) * grow;
    const spread = dir * (8 + 24 * dawn) * grow;
    const y = barkHeight(root, clock);
    const wind = 3.43 * sin(clock + key) + 2.47 * cos(root * .07 - .5 * clock);
    const lean = wind - dir * 7.66 * wave;
    let px = root, py = y;
    const count = 4 + floor(size * 4);
    for (let i = 1; i <= count; i++) {
      const t = i / count;
      const xx = root + spread * sin(t * 1.87) + lean * t * t;
      const yy = y + h * t * (.61 + .39 * t);
      const id = key + i * 37;
      const light = rand(id + 17);
      const theta = 1.56 + .057 * wind + .084 * t * lean;
      const weight = wood * grow * (.79 - .27 * t);
      s.line(px, py, xx, yy, 1.07 - .31 * t, 0x376856, weight);
      s.line(px, py + .31, xx, yy + .31, .39, 0xffcd63, .86 * weight);
      if (i === 1) {
        blade(s, xx, yy, theta - dir * 1.6, 7.8, 2.1, .46, dawn, s.garden.leaf, weight);
        blade(s, xx, yy, theta + dir * 1.81, 7.33, 2.6, -.61, light, s.garden.leaf, weight);
      }
      const sign = i % 2 === 1 ? 1 : -1;
      const length = (6.8 - 3.61 * t + light * 2.76) * (.56 + .44 * grow);
      const spin = ease((u - .097 - .21 * light) / .52);
      const arc = sin(spin * PI);
      const face = (.82 + .18 * sin(id + clock * 1.1)) * (1 - .73 * arc);
      const xpos = xx - spin * (32 + 27 * dawn) + 17 * arc * sign;
      const ypos = yy + spin * (22 + 45 * light) + 9 * arc;
      const angle = theta + sign * (1.18 - .91 * t + .184 * wind) + spin * (3.1 + light * 4);
      const show = blossom * ease((grow - .37 * t) / .39) * ease((s.depth - ypos - length - .5) / 6.5);
      const dye = i % 2 === 0 ? s.garden.magnolia : s.garden.orchid;
      blade(s, xpos, ypos, angle, length, .42 * length * face, sign * .34, .79, dye, .95 * show);
      blade(s, xpos, ypos, angle + sign * .57, length * .79, .38 * length * face,
         -.27, .71, s.garden.blush, show * .79);
      mote(s, xpos, ypos, .71 + .46 * light, show);
      px = xx;
      py = yy;
    }
    if (wood > .01)
      dew(s, px, py + 4, 2.1 + size, wood * grow);
  }

  function runner(s, start, end, t, sign, a) {
    if (a < .01) return;
    let px = start, py = barkHeight(px, t);
    for (let i = 1; i * 4 < end; i++) {
      const x = start + sign * i * 4;
      const turn = x * .083 + .68 * sin(x * .047) - .27 * t;
      const rise = sin(turn);
      const y = barkHeight(x, t) + .74 + rise * (3.08 + 1.72 * cos(x * .16));
      const weight = a * ease((end - i * 4) / 22);
      s.line(px, py, x, y, .77, 0x376856, .91 * weight);
      s.line(px, py + .24, x, y + .24, .47, 0xe5f8b1, .71 * weight);
      if (i % 6 === 4) {
        const key = i * 41 + s.side + sign;
        let angle = sign > 0 ? 1.07 : 2.09;
        angle += .47 * cos(turn);
        blade(s, x, y, angle, 4.21 + rand(key) * 3.87, 1.46, .32 * sign,
           .5 + .47 * rise, s.garden.leaf, weight);
        if (i % 18 === 10)
          bud(s, x, y, angle + sign, 4.6, weight);
        else
          s.light(x - 1, y, 1.18, 0xffcd63, weight);
      }
      px = x;
      py = y;
    }
  }

  function fireflies(s, clock, fill, a) {
    const q = s.energy, u = s.release;
    const glow = a * ease((q - .28) / .69) * (1 - ease((u - .17) / .62));
    if (glow < .005) return;
    const count = floor(s.length / 16) + 1;
    for (let i = 0; i < count; i++) {
      const key = 107 * i + s.side * 313;
      const loc = (i + rand(key)) * s.length / count;
      const gap = min(loc, s.length - loc);
      const visible = glow * ease((fill - gap + 13) / 37);
      if (visible < .008) continue;
      const depth = rand(key + 1);
      const phase = key + clock * (.63 + .94 * depth);
      const light = .5 + .5 * sin(phase);
      const lift = ease((u - .12 * depth) / .58);
      const x = loc + sin(phase * .61) * 4.1 + (s.side < 2 ? 1 : -1) * lift * (21 + 27 * depth);
      let y = (6 + 36 * depth + cos(phase * .77) * 6) * min(1, max(0, s.rim - 7) / 48);
      y += max(0, s.depth - y - 6) * lift * (.16 + .58 * rand(key + 5));
      const ink = visible * (.1 + .87 * light * light);
      if (i % 5 === 0)
        dew(s, x, y, 2.3 + 1.69 * light, ink);
      else
        mote(s, x, y, .64 + .77 * depth, ink);
    }
  }

  const silk = wash(0x511741, 0xb12b65, 0xff8c9b, 0xffedcb);

  function silkmoth(s, x, y, angle, size, flap, bank, a) {
    if (a < .008 || size < .4) return;
    const dx = cos(angle), dy = sin(angle);
    const spread = .22 + .78 * flap;
    const extent = size * 1.51, inv = 1 / size;
    const left = max(0, floor((x - extent) * s.scale));
    const right = min(s.width - 1, floor((x + extent) * s.scale));
    const top = max(0, floor((y - extent) * s.scale));
    const bottom = min(s.height - 1, floor((y + extent) * s.scale));
    const step = 1 / s.scale;
    const rough = 2.33 * size * s.scale;
    s.light(x, y, size * 1.43, 0xf37496, .32 * a);
    for (let j = top; j <= bottom; j++) {
      let target = left + j * s.width;
      const ry = ((j + .5) * step - y) * inv;
      for (let i = left; i <= right; i++, target++) {
        const rx = ((i + .5) * step - x) * inv;
        const across = dx * ry - dy * rx;
        const wing = spread * (1 + (across < 0 ? -bank : bank));
        const t = abs(across) / wing;
        if (t >= 1) continue;
        const up = dx * rx + dy * ry + t * (1 - flap) * .26;
        const fore = up > -.077 + t * .14;
        const p = fore ? t : t / .72;
        if (p >= 1) continue;
        const arc = Math.sqrt(p * (1 - p));
        const scallop = .023 * cos(34 * p - .5);
        const half = fore ? arc * (.49 + .77 * p) : arc * (.43 + .67 * p);
        const center = fore ? .13 + p * p * .59 : -.076 - .42 * p;
        const v = (up - center) / max(.01, half);
        const edge = (half - abs(up - center)) + scallop * p;
        const aa = unit(edge * size * s.scale + .56) *
              unit((1 - p) * rough * wing);
        if (aa < .004) continue;
        const path = abs(v + .18) * .58 + p * (.73 + .06 * v);
        const vein = cos(10.9 * v + 2 * p + .86 * sin(6.6 * p));
        let k = .35 + p * .54 + v * .15 + vein * .092 - .14 * (1 - flap);
        if (fore)
          k += .16 * cos(p * 3.8 - .44);
        const band = unit(1 - 8 * abs(path - .59));
        const ink = k + .31 * band;
        let colour = silk[floor(255 * unit(ink))];
        if (edge < .064 || p > .93)
          colour = edge < .021 ? 0xffcd63 : 0x5d2655;
        else if (path > .74 && vein > .61)
          colour = 0xfff1e8;
        s.blend(target, colour, a * aa * 251);
      }
    }
    for (let sign = -1; sign <= 1; sign += 2) {
      const w = spread * (1 + bank * sign) * sign;
      const px = x + size * (.34 * dx - .68 * w * dy);
      const py = y + size * (.34 * dy + .68 * w * dx);
      s.light(px, py, .212 * size, 0x5d2655, a);
      s.light(px, py, .138 * size, 0xffcd63, a);
      s.light(px + .024 * size, py, .078 * size, 0xfff1e8, a);
      const midX = x + size * (.46 * dx - .093 * sign * dy);
      const midY = y + size * (.46 * dy + .093 * sign * dx);
      const tipX = x + size * (.59 * dx - .24 * sign * dy);
      const tipY = y + size * (.59 * dy + .24 * sign * dx);
      s.line(x, y, midX, midY, .62, 0x5d2655, a);
      s.line(midX, midY, tipX, tipY, .52, 0xffcd63, a);
      s.light(tipX, tipY, .71, 0xfff1e8, a);
      const tailX = x - size * (.55 * dx + .51 * w * dy);
      const tailY = y - size * (.55 * dy - .51 * w * dx);
      const tip = .31 + .17 * flap;
      const xx = tailX - (tip * dx - .14 * w * dy) * size;
      const yy = tailY - (tip * dy + .14 * w * dx) * size;
      s.line(tailX, tailY, xx, yy, size * .08, 0xa12a56, a);
      s.line(tailX, tailY, xx, yy, .43, 0xffb7cc, a);
      s.light(xx, yy, .085 * size, 0xffcd63, a);
    }
    const noseX = x + .22 * size * dx, noseY = y + .22 * size * dy;
    s.line(x - .43 * size * dx, y - .43 * size * dy, noseX, noseY, .14 * size, 0x5d2655, a);
    s.line(x - .33 * size * dx, y - .33 * size * dy, noseX, noseY, .61, 0xffcd63, a);
    s.light(noseX, noseY, .15 * size, 0xffa552, a);
    s.light(noseX, noseY, .081 * size, 0xfff1e8, a);
  }

  function visitor(s, perch, clock, a) {
    if (s.side !== 2 || s.rim < 38 || s.length < 285 || perch < 0 || s.energy < .79) return;
    const u = s.release, alpha = a * ease((s.energy - .79) / .2) * (1 - ease((u - .57) / .39));
    if (alpha < .01) return;
    const home = stems[perch];
    const sail = ease((u - .063) / .84);
    const arc = sin(PI * sail);
    const sweep = sail * 9.8;
    const r = 8.57 + 2.42 * arc;
    const x = home.x + home.radius + 7.48 + cos(clock * 1.69) * 1.98 -
         sail * min(126, home.x * .66) + arc * sin(sweep) * 11;
    let y = min(s.rim - 14, home.y + home.radius + 5.36) + 1.39 * sin(clock * 2.03);
    const height = max(0, s.depth - y - 19);
    y += height * (.87 * sail + .14 * arc + .074 * arc * sin(sweep + 1.4));
    const beat = clock * 1.91 + u * 26.4;
    const opening = .5 + .5 * sin(beat);
    const flap = opening * (.49 + .42 * arc) + .51 - .42 * arc;
    const yaw = 1.91 + .21 * sin(clock) + .42 * arc * cos(sweep);
    silkmoth(s, x, y, yaw, r, flap, cos(beat * .5) * .18, alpha);
  }

  function shoot(s, key, x0, origin, sign, t, height, side, show, age, at) {
    const u = s.release, q = s.energy;
    const sway = sin(t * 1.13 + key * .08) * 1.36 + sin(t * .54 + origin * .014) * 1.72;
    const spring = ease((u - .01 - .056 * age) / .131) * (1 - ease((u - .18) / .37));
    const lean = (sway + side * 8.3 * spring + .67 * s.beat);
    let reach = 11 + (52 + 39 * rand(key + 2)) * ease((q - .054 - .21 * rand(key + 3)) / .44);
    reach = min(reach, max(8, s.length * .5 - origin + 7));
    const h0 = barkHeight(x0, t);
    const room = min(1, s.rim / 62);
    if (origin > 41) {
      const baseX = x0 - sign * (3.4 + 6.2 * rand(key + 3));
      at = spur(s, key + 31, baseX, barkHeight(baseX, t), -sign, .63 * lean, show, age, at);
    }
    let lastX = x0, lastY = h0;
    const season = rand(key + 88);
    const delay = ease((q - .165 - .16 * season) / .33);
    const shoot = ease((q - .079) / .37);
    const wood = show * (1 - ease((u - .195) / .384));
    // A short preview may leave only 28 logical pixels for the
    // whole tree. Bend the tallest tips before they reach the cut.
    const leafScale = .32 + .68 * room;
    const ceiling = s.rim - 16.8 * leafScale;
    const slant = (rand(key + 73) - .39) * 16;
    const count = rand(key + 31) > .29 ? 4 : 3;
    for (let j = 1; j <= 15; j++) {
      const f = j / 15;
      const x = x0 +
           sign * reach * (f + .056 * sin(5 * f * season) + .029 * sin(8 * f)) +
           lean * f * f;
      let y = h0 + height * f * (1.72 - .87 * f) + slant * sin(6.65 * f) * f +
           spring * f * 4.51 + sin(6.8 * f + season * 3.8) * 5.5 * delay * f;
      y = h0 + (y - h0) * room;
      const rise = y - (ceiling - 8);
      if (rise > 0)
        y -= rise * rise / (rise + 8);
      if (wood > .005)
        bark(s, lastX, lastY, x, y, 1.26 - 1.02 * f, wood);
      lastX = x;
      lastY = y;
      if (j !== 4 && j !== 8 && j !== 12 && j !== 15) continue;
      const id = key + j * 123;
      const p = rand(id + 1), r = rand(id + 5);
      const tilt = (j === 4    ? 1.98
             : j === 8  ? -.67
             : j === 12 ? 1.68
                  : .56) +
             1.42 * (r - .5) + .063 * lean;
      const angle = sign === 1 ? tilt : PI - tilt;
      const radius = (5.48 + 5.69 * p) *
              (j === 12   ? .71
              : j === 15 ? 1.04
                   : .96) *
              (.63 + .41 * shoot) * (.54 + .46 * room);
      const stem = (5.2 + 9.2 * r) * (.38 + .62 * shoot) * (.37 + .63 * room);
      const tipX = x + cos(angle) * stem + lean * .16 * f;
      const limit = min(47.6, s.rim - radius * 1.32 - 3.8);
      const tipY = min(limit, max(radius + .8, y + sin(angle) * stem));
      const midX = (tipX + x) * .5 - sign * 2.1, midY = (tipY + y) * .5 + .8;
      let ready = ease((q - .07 - .17 * f) / .26);
      if (j === 15)
        ready = .75 + .25 * ready;
      if (wood > .005) {
        s.line(x, y, midX, midY, .94, 0x59303e, wood);
        s.line(midX, midY, tipX, tipY, .91, 0xbf7961, wood);
        s.light(tipX, tipY, 1.57, 0x376856, wood);
        const leafAngle = angle + sign * (j === 4 ? -1.74 : 1.33) + lean * .061;
        const luster = .54 + .44 * sin(t * .85 + f * 7 + id);
        const weight = wood * (.66 + .34 * shoot);
        blade(s, x, y, leafAngle, (6.7 + 6.3 * p) * leafScale, 1.53 + 1.02 * r, sign * .4,
           luster, s.garden.leaf, weight);
        if (j === 4 || j === 12) {
          const ax = x - sign * (6 + 12 * season) * shoot,
             ay = y + (j === 4 ? -1 : 1) * (3.7 + 2.4 * season) * shoot * room;
          s.line(x, y, ax, ay, .88, 0x77b486, weight * shoot);
          blade(s, ax, ay, angle - sign * .62, (6.4 + 4 * r) * leafScale, 2.26, -sign * .56,
             1 - luster, s.garden.leaf, weight * shoot);
          if (j === 4 || r < .42)
            bud(s, ax, ay, angle + sign * .69, 3.98 + 2.1 * p, weight * shoot);
        }
        if (j !== 15 && shoot > .015) {
          const a = wood * shoot;
          blade(s, midX, midY, angle - sign * .92, 5.7 + 2 * r, 1.34, -sign * .4, 1 - luster,
             s.garden.leaf, a * .81);
          const ax = x + sign * (6.2 + 7 * r), ay = y + (j === 12 ? -1 : 1) * (5.4 + 3 * p) * room;
          s.line(x, y, ax, ay, .57, 0x77b486, .91 * a);
          if (j === 8 || p > .46)
            bud(s, ax, ay, sign > 0 ? .8 : 2.35, 3.54 + 1.6 * p, a);
          else
            blade(s, ax, ay, leafAngle + sign * .88, 6.9, 1.8, .21, luster, s.garden.leaf, a);
        }
      }
      if (count === 3 && j === 8) {
        if (wood > .01)
          bud(s, tipX, tipY, angle, 4.2, wood);
        continue;
      }
      if (ready < .01) continue;
      let opening = ease((q - .198 - .46 * rand(id + 19) - .085 * f) / .23);
      if (j === 8 && r > .5)
        opening *= .26;
      remember(at++, tipX, tipY, id, angle + .136 * lean, radius, opening, age, ready * show);
    }
    return at;
  }

  function orchard(c, length, room, edge, q, t, beat, u, light, show) {
    show *= edge === 2 ? 1 : ease((q - .13) / .26);
    if (show < .002) return;
    const vertical = edge % 2 === 1;
    if (vertical) {
      const join = min(62, room);
      if (length <= join * 2) return;
      c.translate(join, 0);
      length -= join * 2;
    }
    const s = strip(c, length, room, edge, u);
    s.side = edge;
    s.energy = q;
    s.phase = t;
    s.release = u;
    s.beat = beat;
    s.rim = min(s.depth, Math.ceil(62 * s.scale) / s.scale);
    s.garden = light ? dayGarden : nightGarden;
    const level = ease((q - .06) / .82), half = length * .5;
    const fill = 16 + (half + 28) * ease((q - .065) / .646);
    const breeze = sin(t * .88) * .13, side = edge >= 2 ? -1 : 1;
    const spacing = 108, visit = max(0, floor((length * .276 - 28) / spacing));
    const count = 1 + floor(half / spacing);
    let at = 0, perch = -1;
    for (let branch = 0; branch < 2; branch++) {
      const sign = branch === 0 ? 1 : -1, start = branch === 0 ? 0 : length;
      const end = show * (1 - ease((u - .218) / .394)), endX = min(half + 10, fill);
      let lastX = start, lastY = barkHeight(start, t);
      const join = ease((q - .38) / .32);
      if (vertical) lastY += join * (6 - lastY);
      else if (end * join > .002) vine(s, start, sign, t, end * join);
      for (let x = 0; x < endX && end > .002; x += 5) {
        const z = min(endX, x + 5), px = start + sign * z;
        const y = barkHeight(px, t), tip = vertical ? 1 - ease(z / 21) : 0;
        const py = y + tip * join * (6 - y);
        const alpha = end * (1 - tip * (1 - join)) * ease((endX - z) / 18);
        const width = 1.89 - (z / (half + 1)) * 1.23 + .38 * sin(px * .054);
        bark(s, lastX, lastY, px, py, width, alpha);
        lastX = px;
        lastY = py;
      }
      runner(s, start, endX, t, sign, end * ease((q - .13) / .57));
      for (let j = 0; j < count; j++) {
        const key = (branch * 2907 + j * 1479 + edge * 857) * 13;
        const b = rand(key), r = rand(key + 1);
        const origin = spacing * j + 4 + (j === 0 ? 10 : 47) * b + (vertical ? 9 : 0);
        const appear = ease((fill - origin + 20) / 42) * ease((half + 5 - origin) / 32);
        if (appear < .003) continue;
        const x0 = start + sign * origin;
        const h = 2 + (13 + 19 * r) * (.43 + .57 * level) * (.27 + .73 * ease((q - .078) / .42));
        const age = .69 * origin / half + .31 * b;
        const inner = min(spacing * .79, half - origin - 2);
        if (inner > 16) cascade(s, x0 + inner * sign, t, show * appear, key + 92, sign);
        at = shoot(s, key, x0, origin, sign, t, h, side, show * appear, age, at);
        if (branch === 1 && j === visit) perch = at - 1;
      }
    }
    fireflies(s, t, fill, show);
    for (let i = 0; i < at; i++) bloom(s, stems[i], breeze, side);
    visitor(s, perch, t, show);
    s.present(c);
  }

  const caret = {
    shade : "#9c305b", tint : "#ff87a2",
    mark(c, x, y, angle, r, a, light) {
      petal(c, x, y, r * 3, r * 1.4, angle + .44, a, light);
    }
  };
  Wisp.themes.blossom = {caret, ownFade : true, ink : Wisp.letterTile(29, 22, 35, blossom), rim : orchard, petal, silkmoth};
})();
