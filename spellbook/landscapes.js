// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Original procedural illustrations. Runs at export, never in the live page.
function landscape(id, size) {
  "use strict";
  const {line, dot, glow, star, rand, unit} = Wisp.ink;
  const {petal} = Wisp.themes.blossom;
  const {PI, sin, cos, floor, abs, exp, pow, max, min} = Math;
  const canvas = document.createElement("canvas");
  const c = canvas.getContext("2d");
  const tile = size === "card", W = tile ? 300 : 1200, H = tile ? 120 : 196;
  const scale = tile ? 2.1 : 1.25;
  canvas.width = W * scale;
  canvas.height = H * scale;
  c.scale(scale, scale);
  c.lineCap = "round";
  c.lineJoin = "round";
  let salt = tile ? 116 : 303;
  const random = () => rand(++salt);
  const range = (a, b) => a + (b - a) * random();
  const fill = (color, opacity = 1) => {
    c.fillStyle = color;
    c.globalAlpha = unit(opacity);
    c.fill();
  };
  function rect(x, y, w, h, color, opacity) {
    c.fillStyle = color;
    c.globalAlpha = unit(opacity === undefined ? 1 : opacity);
    c.fillRect(x, y, w, h);
  }
  function gradient(x1, y1, x2, y2, ...stops) {
    const g = c.createLinearGradient(x1, y1, x2, y2);
    for (let i = 0; i < stops.length; i++) g.addColorStop(i / (stops.length - 1), stops[i]);
    return g;
  }
  function path(color, ...points) {
    c.beginPath();
    c.moveTo(points[0], points[1]);
    for (let i = 2; i < points.length; i += 2) c.lineTo(points[i], points[i + 1]);
    c.closePath();
    fill(color);
  }
  function arc(x, y, r, a, b, w, color, alpha) {
    c.lineWidth = w;
    c.strokeStyle = color;
    c.globalAlpha = unit(alpha);
    c.beginPath();
    c.arc(x, y, r, a, b);
    c.stroke();
  }
  function shimmer(x, y, r, color, a) {
    glow(c, x, y, 3 * r, color, .76 * a);
    for (let i = 0; i < 4; i++) {
      const len = i < 2 ? r : r * .37;
      const p = PI * i / 4;
      const xx = cos(p) * len, yy = sin(p) * len;
      line(c, x - xx, y - yy, x + xx, y + yy, i < 2 ? .46 : .26, color, .67 * a);
    }
    dot(c, x, y, r * .17, "#fff9e9", a);
  }
  function flecks(count, colors, top = 0) {
    for (let i = 0; i < count; i++) {
      const x = W * random(), y = top + (H - top) * random(), r = pow(random(), 5) * 1.18 + .12;
      const color = colors[i % colors.length];
      const alpha = range(.3, .98) * (tile ? 1 : .8 * unit((y - top) * .046));
      if (r > 1.13)
        shimmer(x, y, r * range(1.1, 3.1), color, alpha);
      else
        dot(c, x, y, r * .53, color, alpha);
    }
  }
  // Fractal silhouettes with faceted ridges and a broken highlight on the sun side.
  function ridge(base, height, color, high, n, tree = false) {
    const y = [];
    y[0] = base - height * .65;
    const steps = 1 << Math.ceil(Math.log2(W * 2));
    y[steps] = base - height * .38;
    for (let k = steps; k > 1; k /= 2) {
      for (let j = 0; j < steps; j += k) {
        y[j + k / 2] = (y[j] + y[j + k]) * .5 + range(-1, 1) * height * min(.4, pow(k * n / steps, .82));
      }
    }
    for (let j = 0; j <= steps; j++) {
      const x = j * W / steps;
      const slope = tile ? .58 + .75 * abs(x / W - .73) : .12 + 1.18 * pow(abs(x / W - .5) * 2, 1.64);
      y[j] = base - height * slope + (y[j] - base + height * .5) * .57;
    }
    c.beginPath();
    c.moveTo(-1, H + 1);
    for (let j = 0; j <= steps; j++) c.lineTo(j * W / steps, y[j]);
    c.lineTo(W + 1, H + 1);
    c.closePath();
    fill(color);
    for (let j = 1; j < steps; j++) {
      const x = j * W / steps, length = max(0, y[j] - y[j - 1]);
      if (tree && random() < .23) {
        const h = range(3, 12) * (tile ? .72 : 1.6);
        pine(x, y[j] + 2, h, color);
      }
      line(c, x, y[j], x - .4, y[j] + length * range(1, 12), .45, high, .08 + .42 * length);
    }
  }
  function pine(x, y, h, color) {
    line(c, x, y, x, y - h, .5, color, .99);
    for (let i = 1; i <= 8; i++) {
      const w = h * i * .018, top = y - h + h * i * .093;
      path(color, x, top - h * .16, x - w, top + h * .12, x, top + h * .07, x + w, top + h * .10);
    }
  }
  function astro(x, y, r, col) {
    for (let i = 0; i < 7; i++) {
      const a = (i + .35) * PI * .29;
      arc(x, y, r, a, a + .71, .55, col, .62);
      dot(c, x + cos(a) * r, y + sin(a) * r, .78, col, .85);
    }
    for (let i = 0; i < 72; i++) {
      const t = 2 * PI * i / 72, d = i % 3 === 0 ? 2.15 : .75;
      line(
          c, x + cos(t) * (r + 1.8), y + sin(t) * (r + 1.8), x + cos(t) * (r + 1.8 + d),
          y + sin(t) * (r + 1.8 + d), .44, col, .58);
    }
  }
  function nebula() {
    // Slow bands of violet ink, punctured by warm glints.
    const edge = tile ? 1 : 3.5;
    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#151024", "#21163a", "#291453", "#0c0c2c"));
      glow(c, 226, 74, 120, "#8341fb", .85);
      glow(c, 258, 90, 64, "#625aff", .96);
    }
    for (let j = 0; j < 75 * edge; j++) {
      const x = random() * W;
      const y = tile ? 108 - x * .24 + 14 * cos(x * .049) :
                       153 - 100 * (.54 + .48 * sin(x * .015)) * abs(x / W - .5);
      glow(
          c, x, y + range(-23, 23), range(5, 36) * (tile ? 1 : 1.8),
          j % 3 === 0     ? "#4742c7" :
              j % 5 === 0 ? "#ffb568" :
                            "#ad4dff",
          tile ? .16 : .085);
    }
    flecks(tile ? 420 : 1020, [ "#a684ff", "#fff0de", "#86c9ff", "#d2adff" ], tile ? 0 : 15);
    const x = tile ? 222 : 938, y = tile ? 55 : 92;
    for (let j = 0; j < 12; j++) {
      const tilt = -.24 + range(-.08, .08), xx = range(.2, 1) * W, yy = range(0, H * .75);
      const d = range(15, 50);
      line(
          c, xx, yy, xx + d, yy + tilt * d, .53, gradient(xx, yy, xx + d, yy, "#fbd687", "#dbc4ff00"),
          tile ? .65 : .22);
    }
    if (tile) {
      glow(c, x, y, 58, "#be86ff", .55);
      astro(x, y, 35, "#ebbb76");
      c.save();
      c.translate(x, y);
      c.rotate(-.22);
      const moon = gradient(-16, -20, 20, 24, "#fffcdb", "#ffe39a", "#de9543");
      const crescent = new Path2D("M 5,-26 A 26,26 0 1 0 26,5 A 22.85,22.85 0 0 1 5,-26Z");
      c.fillStyle = moon;
      c.globalAlpha = 1;
      c.fill(crescent);
      arc(0, 0, 23.8, 1.3, 4.3, .43, "#a06b35", .62);
      for (let i = 0; i < 12; i++) {
        const q = i * .164 + 1.94;
        dot(c, 20 * cos(q), 20 * sin(q), .55, "#ac7232", .48);
      }
      c.restore();
      star(c, x + 10, y - 7, 9, 1, 0, false);
      shimmer(x + 10, y - 7, 6, "#fff3bd", 1);
      shimmer(x - 33, y + 13, 4, "#ffd792", 1);
      shimmer(x + 42, y - 31, 5, "#ffeea1", 1);
    }
    ridge(H + 6, tile ? 26 : 67, "#463977", "#f2b5f9", 8);
    ridge(H + 3, tile ? 20 : 46, "#24204e", "#a798f9", 13, true);
    ridge(H + 4, tile ? 12 : 33, "#100f2f", "#6e64bb", 16, true);
    for (let j = 0; j < 13; j++) {
      c.beginPath();
      for (let xx = -1; xx < W + 3; xx += 2) {
        const u = xx / W;
        const yy = H - 9 - (tile ? 8 : 10) * cos(4 * PI * u + .38 * j) - 5 * sin(u * 33 + .32 * j) -
            (tile ? 18 : 68) * pow(Math.abs(2 * u - 1), 4);
        if (xx < 0)
          c.moveTo(xx, yy);
        else
          c.lineTo(xx, yy);
      }
      c.globalAlpha = (j % 5 === 0 ? .77 : .39);
      c.strokeStyle = [ "#ffe097", "#8f60fb", "#8cd6ff", "#d398ff", "#694ffa" ][j % 5];
      c.lineWidth = j % 4 === 0 ? .93 : .5;
      c.stroke();
    }
    if (!tile) {
      for (const sign of [-1, 1]) {
        c.save();
        if (sign > 0) {
          c.translate(W, 0);
          c.scale(-1, 1);
        }
        for (let i = 0; i < 3; i++) arc(2, 46, 70 + i * 8, .13, 1.52, .75, "#fcc980", .82 - i * .22);
        for (let i = 0; i < 8; i++) {
          const x = range(28, 226), y = H - 15 - 78 * exp(-x / 108) + range(-37, 10);
          shimmer(x, y, range(2, 6), "#ffdc9a", .89);
        }
        c.restore();
      }
    }
    flecks(tile ? 60 : 290, [ "#ffd482", "#b29bff", "#ffffff" ], H * .61);
  }
  function wildfire() {
    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#110c1c", "#361019", "#45120d", "#310e0d"));
      glow(c, 228, 65, 91, "#e52902", .78);
      astro(224, 55, 36, "#fa9a41");
    }
    for (let j = 0; j < (tile ? 62 : 180); j++) {
      const x = random() * W, k = tile ? .68 + abs(x / W - .76) : .21 + abs(x / W - .5) * 1.68;
      const h = range(46, 110) * k;
      glow(c, x, H - h * .32, h * 1.03, j % 2 ? "#f5510b" : "#ff1702", range(.055, .23));
    }
    ridge(H + 7, tile ? 27 : 56, "#732011", "#ff9b3c", 8);
    ridge(H + 3, tile ? 18 : 42, "#320e0c", "#ed4e23", 13);
    for (let j = 0; j < (tile ? 144 : 470); j++) {
      const x = random() * W, k = tile ? .62 + abs(x / W - .76) : .32 + abs(x / W - .5) * 1.42;
      const h = (tile ? 46 : 80) * k * pow(random(), 1.5);
      const w = range(.25, .52) * h;
      const b = range(-.46, .46) * h;
      const y = H + 4;
      c.beginPath();
      c.moveTo(x - w, y);
      c.bezierCurveTo(x - .8 * w, y - h * .64, x + b + w * .55, y - h * .26, x + b, y - h);
      c.bezierCurveTo(x + b + w, y - h * .5, x + .42 * w, y - h * .47, x + w, y);
      fill(gradient(x, y, x, y - h, "#fff295", "#ff970c", "#ff3500", "#ff3e0700"), range(.18, .85));
    }
    for (let j = 0; j < (tile ? 370 : 940); j++) {
      const x = random() * W, y = H - pow(random(), 1.75) * H * (tile ? 1 : .39 + 1.25 * abs(x / W - .5));
      const r = range(.3, 1.9), s = range(.3, 1.2);
      glow(c, x, y, r * 3.45, "#ef2603", s * .74);
      line(c, x - .36 * r, y + r, x + .61 * r, y - r, r * .53, j % 3 ? "#ff9139" : "#fff7a0", s * .94);
    }
    if (!tile) return;
    // A crown of translucent folds. Build the silhouette from the outside
    // in, leaving dark gaps between the rising sheets of fire.
    c.save();
    c.translate(221, 91);
    glow(c, 1, -24, 67, "#eb2601", .67);
    glow(c, 1, -27, 38, "#ff7a02", .74);
    function plume(x, y, h, w, lean, turn, alpha) {
      const flow = (u, side) => {
        const spiral = sin(u * 7.7 + turn) + .39 * sin(u * 13 - turn * 1.6);
        const bend = w * spiral * u * 1.24 + lean * u;
        return x + bend + w * side * pow(max(0, 1 - u), .84) * (.91 + .17 * cos(10 * u + turn));
      };
      for (let layer = 0; layer < 4; layer++) {
        const reach = [1, .89, .72, .41][layer], width = [1, .8, .46, .25][layer];
        const red = ["#e42201", "#ff4300", "#ff9a08", "#fff8a9"][layer];
        const hot = ["#fd4101", "#ff9e14", "#fff4a8", "#fffef6"][layer];
        c.beginPath();
        for (const sign of [1, -1])
          for (let i = 0; i <= 68; i++) {
            const v = sign > 0 ? i / 68 : 1 - i / 68, u = v * reach;
            const edge = sign * width * sin(pow(v, .53) * PI) * (1 + .07 * sin(33 * v + turn));
            c.lineTo(flow(u, edge + .14 * layer * v), y - h * u);
          }
        c.closePath();
        fill(gradient(x, y, x, y - h * reach, hot, hot, red, red + "39"), alpha);
      }
      for (let i = 0; i < 13; i++) {
        const sign = range(-1, 1), start = random() * .37;
        const end = min(.97, start + range(.16, .84));
        c.beginPath();
        for (let j = 0; j <= 37; j++) {
          const u = start + (end - start) * j / 37;
          c.lineTo(flow(u, sign + sin(12 * u + i) * .09), y - h * u);
        }
        c.lineWidth = range(.22, .85);
        c.strokeStyle = i % 3 ? "#fffdad" : "#ff4617";
        c.globalAlpha = range(.21, .83) * alpha;
        c.stroke();
      }
    }
    plume(-5, -3, 66, 18, 15, .2, .71);
    plume(6, -5, 56, 21, 18, 1, .82);
    plume(-8, -2, 58, 15, -17, 2.4, .89);
    plume(6, -3, 84, 15, -3, .42, .99);
    plume(5, 0, 53, 12, -8, 4.6, 1);
    plume(-4, -1, 38, 11, 14, 2.4, .93);
    for (let j = 0; j < 45; j++) {
      const x = range(-41, 41), y = range(-77, 1), k = range(.36, 1.36);
      glow(c, x, y, k * 2.7, "#ff5200", .86);
      line(c, x, y, x + k, y - k * 2.2, k * .61, j % 4 ? "#ffb14d" : "#fffccb", .82);
    }
    c.restore();
  }

  function resync() {
    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#05101a", "#042427", "#00221f", "#031317"));
      glow(c, 222, 59, 75, "#147258", .46);
    }
    function glyph(x, y, n, a, f) {
      const rune = (floor(rand(n) * 32768) & 0x597d) | 0x0082;
      for (let j = 0; j < 15; j++)
        if (rune & (1 << j))
          rect(x + (j % 3) * f, y + floor(j / 3) * f, f * .87, f * .87, n % 4 ? "#52fc99" : "#49e9f7", a);
    }
    for (let i = 0; i < W / 7; i++) {
      const x = i * 7 + 1,
            top = tile ? range(-92, 16) : H - range(15, 148) * (.24 + abs(x / W - .5) * 1.51);
      let y = top;
      const len = floor(range(3, 23));
      for (let j = 0; j < len; j++) {
        const a = tile ? .08 + .42 * pow(j / len, 2) : .8 * unit((y - top) / 42) * unit((y - H + 117) / 59);
        glyph(x, y, i * 317 + j * 7, a, 1.3);
        if (j === len - 1) glow(c, x + 2, y + 5, 8, "#3dff98", a);
        y += 9;
      }
      if (i % 6 === 0) rect(x, top, .7, 9 * len, "#66ffe2", .21);
    }
    for (let j = 0; j < W * .33; j++) {
      const x = random() * W, y = tile ? random() * H : H - pow(random(), 2) * (30 + 111 * abs(x / W - .5));
      rect(x, y, range(6, 43), range(.25, 2), j % 3 ? "#36e7c6" : "#67f9f9", range(.08, .62));
    }
    for (let j = 0; j < H; j += 3) rect(0, j, W, 1, "#0b151b", tile ? .25 : .10 * pow(j / H, 2.2));
    if (!tile) return;
    // Interlocked trace cube. Its slices shift independently like Glitch's bits.
    const x = 223, y = 58;
    glow(c, x, y, 51, "#19fd8a", .4);
    for (let k = 0; k < 3; k++) {
      const r = 32 - k * 9.7;
      for (let i = 0; i < 6; i++) {
        const a = PI / 3 * i + PI * .5, b = a + PI / 3;
        const dx = cos(a) * r, dy = sin(a) * r, xx = x + dx, yy = y + dy;
        if (k === 0 && i % 2 === 0) line(c, xx, yy, x, y, 1.9, "#aafdd6", .92);
        line(c, xx, yy, x + cos(b) * r, y + sin(b) * r, 4.8, "#005b50", .66);
        line(c, xx, yy, x + cos(b) * r, y + sin(b) * r, k ? 1.34 : 2.2, i % 2 ? "#7aff9d" : "#5df7fd", 1);
        rect(xx - 1.6, yy - 1.6, 3.2, 3.2, "#dbffe0", 1);
      }
    }
    for (const i of [-1, 1])
      for (const j of [-1, 1]) {
        const xx = x + i * 39, yy = y + j * 33;
        line(c, xx, yy, xx - i * 8, yy, 1.2, "#76ffd2", 1);
        line(c, xx, yy, xx, yy - j * 6, 1.2, "#76ffd2", 1);
      }
    for (const dy of [-18, 6, 12, 26]) {
      const dx = dy === 6 ? 6 : -4;
      const h = dy === 6 ? 4 : 1;
      c.drawImage(
          canvas, (x - 40) * scale, (y + dy) * scale, 80 * scale, h * scale, x - 40 + dx, y + dy, 80, h);
      rect(x - 37 + dx, y + dy, 80, 1, "#4bffd0", .5);
    }
    rect(x - 3, y - 3, 6, 6, "#e1ffee");
  }
  function orchard() {
    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#180f27", "#462339", "#7a334b", "#3c1735"));
      glow(c, 226, 53, 77, "#fe8d99", .74);
      dot(c, 226, 53, 31, "#ffe9e4", .91);
      glow(c, 226, 46, 35, "#fff7eb", .97);
      arc(226, 53, 34, 0, PI * 2, .5, "#ffcca3", .96);
    } else {
      for (let i = 0; i < 34; i++) {
        const x = random() * W;
        glow(c, x, H - 57 * abs(x / W - .5), range(20, 135), "#d04078", .17);
      }
    }
    flecks(tile ? 220 : 680, [ "#ffd6b3", "#fff0fc", "#fd7a9d" ], tile ? 0 : 52);
    function bloom(x, y, r) {
      const angle = random() * 2 * PI;
      for (let j = 0; j < 5; j++) {
        const turn = angle + j * 2 * PI / 5;
        petal(c, x, y, r * range(.88, 1.12), r * range(.45, .64), turn, 1, false);
        for (let k = 0; k < 3; k++) {
          const a = turn + range(-.39, .39);
          const xx = x + cos(a) * r * .47, yy = y + sin(a) * r * .47;
          line(c, x, y, xx, yy, .36, "#fee9b7", .94);
          dot(c, xx, yy, .61, "#ffdd71", 1);
        }
      }
      glow(c, x, y, r * .82, "#fc4180", .68);
      dot(c, x, y, r * .17, "#ffcc78", 1);
    }
    function bough(x, y, bearing, len, width, depth) {
      let a = bearing;
      const count = depth ? 8 : 5;
      for (let j = 0; j < count; j++) {
        const xx = x + cos(a) * len / count, yy = y + sin(a) * len / count;
        const w = width * (1 - .62 * j / count);
        line(c, x, y, xx, yy, w, "#2b1224", 1);
        line(c, x, y - w * .39, xx, yy - w * .39, w * .18, "#bc7c72", .94);
        if (j % 3 === 2 && depth > 0) {
          bough(
              xx, yy, a + (j === 5 ? .85 : -.86) + range(-.17, .18), len * range(.27, .52), w * .43,
              depth - 1);
        }
        // Small secondary buds attach directly to the joints. Separate
        // seeds keep the silhouette independent of blossom density.
        if (depth >= 1 && (j === 2 || j === 5 || j === 7)) {
          const hold = salt, n = Math.abs(Math.round(x * 7 + y * 17));
          salt = n;
          const t = a + (j === 5 ? 1.1 : -.7), r = range(6, 10) * (tile ? .82 : 1.2);
          const bx = xx + r * cos(t), by = yy + r * sin(t);
          line(c, xx, yy, bx, by, .87, "#944b5a", .95);
          petal(c, xx, yy, r, 2.8, t + .8, .94, false, true);
          bloom(bx, by, r * .8);
          if (depth === 2 || j === 5) bloom(xx, yy, r * .47);
          salt = hold;
        }
        if (depth === 0 && j >= 3) {
          if (random() > .5) petal(c, xx, yy, range(8, 17), 4, a + .9, .86, false, true);
          if (random() < .71)
            bloom(xx, yy, range(3.3, 9.6));
          else
            petal(c, xx, yy, 8, 3.3, a, 1, false);
        }
        x = xx;
        y = yy;
        a += range(-.35, .28);
      }
      if (!depth) bloom(x, y, range(5, 9.8));
    }
    if (tile) {
      bough(307, 104, -2.9, 161, 11, 2);
      bough(303, -2, 2.84, 90, 5, 1);
      bough(278, 95, -2.26, 78, 4, 1);
      bloom(223, 64, 15);
      bloom(249, 74, 13);
      bloom(205, 51, 9);
    } else {
      bough(-6, 172, -.12, 392, 11, 3);
      bough(1205, 172, -3, 358, 12, 3);
      bough(1202, 171, -2.76, 221, 8, 2);
      bough(-8, 164, -.36, 182, 7, 2);
    }
    for (let i = 0; i < (tile ? 26 : 88); i++) {
      const x = random() * W;
      const y = tile ? random() * H : H - random() * (48 + 136 * abs(x / W - .5));
      const f = range(.15, .88);
      petal(c, x, y, f * 11, f * 3.55, range(-1, .6), f, false);
    }
  }
  function kaleidoscope() {
    const colors = ["#9367ff", "#f62dba", "#fa9a58", "#7af7ff", "#3a9aff"];
    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#13102b", "#250950", "#0b183b"));
      glow(c, 176, 19, 148, "#ba259f", .52);
      glow(c, 218, H, 140, "#205cff", .66);
      glow(c, 291, 5, 82, "#37efff", .39);
    }
    const cx = tile ? 231 : W * .5, cy = tile ? 59 : H + 32;
    const size = tile ? 51 : 93;
    c.save();
    if (!tile) {
      c.translate(0, H + 6);
      c.scale(1, -1);
      Wisp.themes.kaleidoscope.rim(c, W, H, 2, .99, 4.52, .8, .117, false, .94, scale);
      c.restore();
      c.save();
    }

    // Each triangular mirror holds a folded strip of the same illuminated film.
    c.translate(cx, cy);
    for (let ring = 2; ring >= 0; --ring) {
      const r = size * [1, 1.65, 2.9][ring];
      const opacity = tile ? [1, .6, .26][ring] : [.87, .22, .07][ring];
      for (let k = 0; k < 12; ++k) {
        c.save();
        c.rotate((k - .5 + .2 * ring) * PI / 6);
        c.scale(1, k % 2 ? -1 : 1);
        const glint = colors[(k % 2 + ring + 1) % colors.length];
        const fringe = colors[(ring + 3) % colors.length];
        const glass = gradient(r * .23, -.26 * r, .83 * r, .13 * r, "#130434", glint, "#3019bb", "#16063a", fringe);
        const blade = gradient(0, 0, r, .095 * r, "#fff2ce", "#75ecff", "#2936aa", glint, "#e3ffff");
        const pin = gradient(r * .1, 0, r * .77, 0, "#ffb0ca", "#32078f", "#00e5ff", "#fcfffe");
        c.beginPath();
        c.moveTo(r * .02, 0);
        c.bezierCurveTo(r * .31, -r * .19, r * .48, -r * .29, r * 1.05, -r * .23);
        c.lineTo(r * .79, r * .052);
        c.lineTo(r * .56, r * .12);
        c.closePath();
        fill(glass, .88 * opacity);
        c.beginPath();
        c.moveTo(0, 0);
        c.lineTo(r * .56, r * .106);
        c.lineTo(r * .952, -r * .19);
        c.quadraticCurveTo(r * .54, r * .049, 0, 0);
        fill(blade, .86 * opacity);
        c.beginPath();
        c.moveTo(r * .262, r * .052);
        c.lineTo(r * .56, r * .106);
        c.lineTo(r * .67, -r * .033);
        fill(pin, opacity);
        for (let i = 0; i < 7; i++) {
          const f = i / 7;
          c.beginPath();
          c.moveTo(r * (.02 + f * .12), -r * f * .02);
          c.bezierCurveTo(r * .23, -r * (.17 + .13 * f), r * .61, -r * (.3 + .22 * f), r * (1.06 + f * .37), -r * (.23 + .38 * f));
          c.lineWidth = i ? .22 : .51;
          c.strokeStyle = i % 2 ? glint : pin;
          c.globalAlpha = opacity * (1 - .79 * f);
          c.stroke();
        }
        if (!ring) {
          line(c, 0, 0, r * .56, r * .106, .43, "#ffffff", .89);
          line(c, r * .56, r * .106, r * 1.05, -r * .23, .54, "#effdff", .89);
          shimmer(r * .56, r * .106, 2.3, glint, .97);
          shimmer(r * 1.05, -r * .23, 3.5, fringe, .81);
        }
        c.restore();
      }
    }
    c.restore();
    glow(c, cx, cy, .44 * size, "#ef2cff", .8);
    for (let i = 0; i < 6; i++) {
      const angle = i * PI / 6, r = size * (.37 + .26 * (i % 2));
      line(c, cx + r * cos(angle), cy + r * sin(angle), cx - r * cos(angle), cy - r * sin(angle),
           .31, i % 2 ? "#ffe0ae" : "#74f7ff", .63);
    }
    shimmer(cx, cy, size * .19, "#fff9ef", 1);
    flecks(tile ? 210 : 465, colors, tile ? 0 : 79);
    if (!tile) {
      c.globalCompositeOperation = "destination-in";
      rect(0, 0, W, H, gradient(0, 0, 0, H * .52, "#0000", "#0004", "#000f"));
      c.globalCompositeOperation = "source-over";
    }
  }
  ({magic : nebula, warlord : wildfire, glitch : resync, blossom : orchard, kaleidoscope})[id]();
  return canvas;
}
