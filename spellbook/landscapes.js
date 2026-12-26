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
    const joints = [];
    function hanging(targetX, targetY, h, lean, n) {
      const score = ([x, y]) => (x - targetX) ** 2 + (y - targetY) ** 2;
      const [x, y] = joints.reduce((a, b) => score(a) < score(b) ? a : b);
      let lastX = x, lastY = y;
      for (let j = 1; j <= n; j++) {
        const t = j / n;
        const px = x + h * lean * sin(1.79 * t) + h * .079 * sin(7.7 * t);
        const py = y + h * t * (.62 + .38 * t);
        const a = (j % 2 ? 1 : -1) * (.94 - .38 * t) + 1.52 + lean;
        const size = (8.2 - 5.1 * t + 1.4 * rand(j * 291 + n)) * (tile ? .78 : 1.3);
        line(c, lastX, lastY, px, py, 1.18 - .67 * t, "#53273b", .97);
        line(c, lastX + .46, lastY, px + .46, py, .45, "#ffe99e", .91);
        petal(c, px, py, size, size * .49, a, .94, false, false, .36, .75, j % 2 ? 2 : 1);
        petal(c, px, py, size * .81, size * .4, a - .54, .96, false, false, -.4, .63, 0);
        if (j === 1) petal(c, px, py, size * 1.47, size * .57, a + 1.81, .87, false, true, .45);
        dot(c, px, py, 1.19 - .52 * t, "#ffdb8c", .91);
        lastX = px;
        lastY = py;
      }
      shimmer(lastX + 1.1, lastY + 7.3, 2.53, "#ffba58", .96);
    }
    function moth(x, y, radius, tilt) {
      glow(c, x, y, 3.5 * radius, "#ff8d69", .32);
      const s = new Wisp.Surface(), half = Math.ceil(radius * 1.7);
      s.start(half * 2, half * 2, 3);
      Wisp.themes.blossom.silkmoth(s, half, half, tilt, radius, .91, .17, 1);
      c.save();
      c.translate(x - half, y - half);
      c.globalAlpha = 1;
      s.present(c);
      c.restore();
    }

    if (tile) {
      rect(0, 0, W, H, gradient(0, 0, W, H, "#120e28", "#321937", "#882f54", "#421332"));
      glow(c, 226, 51, 83, "#ffa292", .91);
      dot(c, 226, 51, 31, gradient(226, 18, 226, 82, "#fff8e4", "#ffded8"), .98);
      arc(226, 51, 34, 0, PI * 2, .61, "#ffcca3", 1);
      arc(226, 51, 36.6, .1, 5.81, .21, "#ffdfc7", 1);
      for (let k = 0; k < 51; k++) {
        const a = k * 2 * PI / 51, len = k % 3 === 0 ? 40 : 38.2;
        line(c, 226 + 36.6 * cos(a), 51 + 36.6 * sin(a), 226 + len * cos(a), 51 + len * sin(a),
             .37, "#ffcca3", .8);
      }
    } else {
      // Far hills fall below the empty writing area. Only the two near
      // banks carry the long drooping sprays and gilded branch tips.
      for (let i = 0; i < 34; i++) {
        const x = random() * W;
        glow(c, x, H - 57 * abs(x / W - .5), range(20, 135), "#d04078", .17);
      }
      for (let k = 0; k < 3; k++) {
        c.beginPath();
        c.moveTo(0, H);
        for (let x = 0; x <= W; x++) {
          const d = pow(abs(2 * x / W - 1), 1.67);
          const height = 36 + 66 * d + sin(x * .019 + k * 2) * 11 + 5 * cos(x * .055 - k);
          c.lineTo(x, H - (1 - .264 * k) * height + rand(x + 139 * k) * 2.64);
        }
        c.lineTo(W, H);
        c.closePath();
        fill(["#b7608d", "#944479", "#55265e"][k], .26 + .035 * k);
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
        joints.push([xx, yy]);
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
      bough(307, 110, -2.9, 189, 10.6, 2);
      bough(311, 9, 3.04, 104, 5.6, 1);
      hanging(284, 11, 38, -.26, 7);
      hanging(267, 17, 23, .21, 5);
      // Wind the foreground stem round the moon and let leaves tuck
      // under the three flowers, well away from the moth's wing tips.
      const twig = Wisp.ink.curve;
      twig(c, 274, 104, 238, 113, 258, 65, 200, 83, 2.91, "#3b172c", 1);
      twig(c, 274, 103, 238, 112, 258, 64, 200, 82, .84, "#d28c64", .97);
      twig(c, 251, 95, 232, 89, 219, 63, 178, 88, 1.22, "#56263c", 1);
      joints.push([178, 88]);
      hanging(178, 88, 19, -.49, 4);
      for (const [x, y, theta] of [[196,81,2.91], [204,81,2.31], [243,88,.65], [244,82,5.08], [230,82,1.36]])
        petal(c, x, y, 17.3, 4.36, theta, 1, false, true, -.41);
      bloom(179, 87, 5.4);
      bloom(235, 93, 5.74);
      bloom(224, 78, 16);
      bloom(246, 85, 11.8);
      bloom(202, 83, 9.3);
      moth(230, 44, 18.8, -1.19);
    } else {
      bough(-6, 172, -.12, 392, 11, 3);
      bough(1205, 172, -3, 358, 12, 3);
      bough(1202, 171, -2.76, 221, 8, 2);
      bough(-8, 164, -.36, 182, 7, 2);
      hanging(84, 158, 29, .52, 5);
      hanging(220, 136, 36, .64, 7);
      hanging(319, 142, 28, .34, 5);
      hanging(1063, 98, 44, -.37, 8);
      hanging(1020, 124, 46, -.57, 9);
      hanging(953, 143, 27, -.33, 6);
      moth(343, 113, 16.8, -.95);
      moth(900, 96, 21.4, 4.24);
    }
    for (let i = 0; i < (tile ? 26 : 88); i++) {
      const x = random() * W;
      const y = tile ? random() * H : H - random() * (48 + 136 * abs(x / W - .5));
      const f = range(.15, .88);
      petal(c, x, y, f * 11, f * 3.55, range(-1, .6), f, false);
    }
  }
  // A break in the storm. A stack of distant headlands frames a lateen
  // sail. Bands of warm light skim the windward side of the little waves.
  function monsoon() {
    const sky = tile ? 76 : 142, sun = tile ? 238 : 905;
    const cy = sky - (tile ? 19 : 24), radius = tile ? 21 : 27;
    const span = tile ? 124 : 310;
    const waterline = tile ? 91 : 168;
    const boat = sun - (tile ? 10 : 16);
    const blue = "#5de9ff", gold = "#ffdd9f", silk = "#fff5d4";

    rect(0, 0, W, sky + 2, gradient(0, 0, 0, sky + 2, "#0a1232", "#123b68", "#2e819a", "#96cfc5"));
    c.save();
    c.translate(sun, cy + 7);
    c.scale(1.85, 1);
    glow(c, 0, 0, 162, "#67dffb", .43);
    glow(c, 0, 0, 111, "#ff8965", .86);
    c.restore();
    glow(c, sun, cy, radius * 2.14, "#fff6ac", .83);
    dot(c, sun, cy, radius, gradient(0, cy - radius, 0, sky, "#fffdec", "#fff0ad", "#ffa566"), 1);
    arc(sun, cy, radius + 3.7, 3.07, 5.63, .52, "#ffefad", .61);
    arc(sun, cy, radius + 5.2, 3.79, 4.71, .36, "#fffbdb", .49);

    // Broken layers of scudding cloud with a thin luminous underside.
    for (let i = 0; i < (tile ? 64 : 217); i++) {
      const x = range(-27, W + 15), y = sky * range(.09, .89);
      const k = exp(-abs(x - sun) / 52);
      const w = range(7, 39), h = range(.27, 3.47);
      const g = gradient(x - w, y, x + w, y, "#448eaf00", k > .44 ? "#eaa2a4" : "#316891", "#82dafe00");
      c.beginPath();
      c.ellipse(x, y, w, h, -.027, 0, PI * 2);
      fill(g, range(.21, .53));
      line(c, x - w * .72, y + h, x + .56 * w, y + .86 * h - .37, .47, k > .31 ? gold : "#6ad9ff", .15 + .37 * k);
    }

    function coast(layer, tint, shadow) {
      const height = tile ? [27, 31, 40][layer] : [54, 46, 73][layer];
      const bias = layer * 33;
      const points = [];
      for (let x = -1; x <= W + 1; x++) {
        const dx = abs((x - sun) / span);
        const off = x + layer * 93;
        const hills = .54 + .26 * cos(off * .048) + .15 * sin(off * .088) + .061 * sin(x * .247);
        const peak = pow(abs(sin(.023 * x + bias)), 8) * .25 + .032 * random();
        const haze = unit(dx * 1.54 - .062 - layer * .34);
        const y = sky + 2 - (1.04 - .21 * layer) * height * (hills + peak) * haze;
        points.push(y);
      }
      c.beginPath();
      c.moveTo(0, sky + 2);
      for (let i = 0; i < points.length; i++) c.lineTo(i - 1, points[i]);
      c.lineTo(W, sky + 2);
      c.closePath();
      fill(gradient(0, sky - height * .75, 0, sky, shadow, tint));
      for (let i = 1; i < points.length - 1; i++) {
        const dx = i > sun ? -1 : 1, y = points[i];
        if (points[i + dx] - y > .24 && y < sky - 6) {
          const depth = min(sky - y, random() * (sky - y) * .41);
          line(c, i - 1, y, i - 1 + depth * dx * .73, y + depth, .81, "#9de8ff", .14);
        }
        if (layer === 2 && y < sky - 5 && random() < .33)
          pine(i - 1, y + 1.61, range(1.9, 5.4), shadow);
      }
    }
    coast(0, "#a6c4bf", "#446580");
    coast(1, "#4b8d9e", "#1b446b");
    coast(2, "#115174", "#0a2749");
    rect(0, sky, W, H - sky, gradient(0, sky, 0, H, "#57c4d2", "#13638f", "#0d3766", "#081939"));
    glow(c, sun, sky, span * .49, "#ffba73", .63);
    line(c, sun - 44, sky, sun + 53, sky, .91, silk, .73);

    for (let i = 0; i < (tile ? 1720 : 5400); i++) {
      const x = range(-4, W), f = random(), y = sky + f * (H - sky);
      const ripple = sin(.29 * x + y * .72) * sin(.31 * y);
      const len = (1.84 + 6.3 * f) * (.29 + random());
      const light = exp(-abs(x - sun + sin(4 * y) * 6.3) / (9 + f * 18));
      const crest = random() > .55;
      const color = crest ? (light > random() ? gold : blue) : "#052252";
      const v = crest ? .11 + light * .75 : .24;
      line(c, x, y, x + len, y + .21 * ripple * f, .28 + .58 * f, color, v * range(.43, 1.49));
    }
    for (let i = 0; i < 184; i++) {
      const f = pow(random(), 1.27);
      const x = sun + (random() - random()) * (7.6 + f * 26);
      const y = sky + (H - sky) * f;
      const w = (.29 + random()) * (1 + f * 5.3);
      line(c, x - w, y, x + w, y - .28, .23 + .48 * f, i % 2 ? "#fe9b42" : silk, .78);
    }

    c.save();
    c.translate(boat, waterline);
    if (!tile) c.scale(1.41, 1.41);
    c.rotate(.044);
    // Wind bows each panel out of the straight rigging. The narrow
    // jibs face the lit horizon, the lee sail falls into blue shadow.
    const mast = "#0b2241";
    line(c, -2, -53, -2, 1, 1.12, mast, 1);
    line(c, -1.39, -53, -1.39, -3, .46, gold, .91);
    line(c, -2, -49, -26, -4, .34, mast, .76);
    line(c, -2, -51, 23, -3, .29, mast, .84);
    for (let j = 0; j < 2; j++) {
      const side = j ? -1 : 1;
      const depth = j ? 44 : 50, reach = j ? 19 : 16;
      const base = j ? -4 : -.33;
      const curve = j ? 2.6 : 7.51;
      const x = v => base + side * (reach * v + curve * sin(PI * v));
      const y = v => 1 - depth + v * (depth - 8);
      c.beginPath();
      c.moveTo(x(0), y(0));
      for (let k = 1; k <= 28; k++) c.lineTo(x(k / 28), y(k / 28));
      c.quadraticCurveTo(base + reach * .5 * side, -10, base, -6);
      c.lineTo(base, y(0));
      fill(gradient(x(0), 0, x(1), 0, ...(j ?
          ["#12517a", "#066782", "#154977", "#152f51"] :
          ["#ffdc7a", "#fff8ce", "#ee9e49", "#cd532f"])));
      for (let k = 0; k <= 8; k++) {
        const f = .13 + k * .1;
        line(c, base, y(f) + .22, x(f), y(f), .32, j ? blue : "#935135", .6);
      }
      line(c, base, -6, x(1), -7.44, .85, mast, 1);
    }
    path("#ed6d3d", -2, -53, -12, -52, -6, -50, -2, -50);
    path(mast, -26, -5, -11, -4, 17, -5, 26, -7, 18, .35, -18, .1);
    line(c, -16, -2, 20, -3.4, .66, "#3f96aa", .87);
    for (const x of [-15, -9, 7, 12]) dot(c, x, -3.1, .64, silk, .97);
    glow(c, -7, -5, 7, "#ff802f", .87);
    dot(c, -7, -5.6, 1.42, silk, 1);
    for (let i = 0; i < 133; i++) {
      const f = random(), x = range(-20, 16) * (1 - f * .67) + sin(f * 40);
      line(c, x, f * 21, x + range(1, 5), 21 * f, .69, x < 0 ? mast : gold, .72 * (1 - f));
    }
    line(c, -32, .29, 23, .19, .68, "#c3ffff", .71);
    c.restore();

    for (let i = 0; i < (tile ? 134 : 511); i++) {
      const x = range(0, W + 13), y = range(-13, H);
      const d = pow(random(), 2), fall = 4 + d * 17;
      const opacity = (.11 + .46 * d) * unit(abs(x - sun) / 79);
      line(c, x, y, x - fall * .32, y + fall, .31 + d * .17, "#aff9ff", opacity);
      if (d > .84) dot(c, x - fall * .32, y + fall, .64, "#ebffff", opacity * 1.58);
    }
    for (let i = 0; i < 6; i++) {
      const x = sun - (tile ? 48 : 74) + range(-21, 16);
      const y = cy - 7 + range(-14, 6);
      const r = range(.66, 1.61);
      line(c, x, y, x - r * 1.65, y - r, .73, "#132950", .9);
      line(c, x, y, x + 1.25 * r, y - r * .72, .76, "#132950", .9);
    }
    shimmer(sun + 16, sky + 12, 3.76, silk, .9);
    shimmer(sun - 34, sky + 5, 1.76, silk, .9);
    if (!tile) {
      c.globalCompositeOperation = "destination-in";
      rect(0, 0, W, H, gradient(0, 0, 0, H * .74, "#0000", "#0000", "#0003", "#000a", "#000f"));
      c.globalCompositeOperation = "source-over";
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
  ({magic : nebula, warlord : wildfire, glitch : resync, blossom : orchard, kaleidoscope, monsoon})[id]();
  return canvas;
}
