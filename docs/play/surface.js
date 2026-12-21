// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Reuse an edge buffer and limit conversion to the rows containing live light.
(() => {
  "use strict";
  const {ceil, floor, max, min, round, imul} = Math;
  const {unit} = Wisp.ink;
  const rb = 0xff00ff, green = 0xff00;
  const straight = gain => {
    const table = new Uint8ClampedArray(65536);
    for (let a = 1; a < 256; ++a)
      for (let value = 0; value < 256; ++value)
        table[(a << 8) + value] = value * (gain * 255 / a);
    return table;
  };
  let full, dim;
  class Surface {
    constructor() {
      this.canvas = document.createElement("canvas");
      this.ctx = this.canvas.getContext("2d");
    }

    start(length, depth, scale, growth = 1) {
      const width = max(1, round(length * scale));
      const capacity = max(1, ceil(depth * scale));
      const start = min(capacity, ceil(62 * scale));
      this.height = start + round((capacity - start) * growth);
      if (this.width !== width || this.canvas.height !== capacity || !this.frame) {
        this.canvas.width = this.width = width;
        this.canvas.height = capacity;
        this.frame = this.ctx.createImageData(width, capacity);
        this.pixels = new Uint32Array(width * capacity);
      }
      this.pixels.fill(0, 0, this.height * width);
      this.scale = scale;
      this.room = depth;
      this.used = 0;
      this.length = width / scale;
    }

    // Composite as premultiplied ARGB. Canvas accepts straight RGBA.
    blend(i, rgb, opacity) {
      const a = min(255, opacity | 0);
      if (a <= 0) return;
      const b = this.pixels[i], k = 256 - a;
      const redBlue = (imul(rgb & rb, a + 1) >>> 8 & rb) + (imul(b & rb, k) >>> 8 & rb);
      const alphaGreen = (a << 24) + ((rgb & green) * (a + 1) >>> 8 & green) + (imul((b >>> 8) & rb, k) & 0xff00ff00);
      this.pixels[i] = redBlue + alphaGreen;
      if (i >= this.used) this.used = i + 1;
    }

    finish(light, rows = this.height) {
      const bytes = this.frame.data;
      const channel = light ? (dim ||= straight(.81)) : (full ||= straight(1));
      const limit = rows * this.width;
      for (let i = 0, k = 0; i < limit; i++, k += 4) {
        const pix = this.pixels[i], alpha = pix >>> 24;
        bytes[k + 3] = alpha;
        if (!alpha) continue;
        const at = alpha << 8;
        bytes[k] = channel[pix >>> 16];
        bytes[k + 1] = channel[at + (pix >>> 8 & 255)];
        bytes[k + 2] = channel[at + (pix & 255)];
      }
      // Fractional scaling can sample one row beyond a shrinking crop.
      const upload = min(this.canvas.height, rows + 1);
      bytes.fill(0, 4 * limit, 4 * upload * this.width);
      this.ctx.putImageData(this.frame, 0, 0, 0, 0, this.width, upload);
    }

    light(x, y, radius, color, alpha) {
      const cx = x * this.scale - .5, cy = y * this.scale - .5;
      const r = max(.88, radius * this.scale + .45), k = 1 / (r * r);
      const x0 = max(0, ceil(cx - r)), x1 = min(this.width - 1, floor(cx + r));
      const y0 = max(0, ceil(cy - r)), y1 = min(this.height - 1, floor(cy + r));
      for (let j = y0; j <= y1; j++) {
        const v = 1 - (j - cy) * (j - cy) * k;
        for (let i = x0; i <= x1; i++) {
          const d = v - (i - cx) * (i - cx) * k;
          if (d > 0) this.blend(j * this.width + i, color, 255 * alpha * d * d);
        }
      }
    }

    line(x, y, xx, yy, size, color, a) {
      if (a < .004 || size <= 0) return;
      const s = this.scale;
      x = x * s - .5;
      y = y * s - .5;
      xx = xx * s - .5;
      yy = yy * s - .5;
      const dx = xx - x, dy = yy - y, inv = 1 / max(.0001, dx * dx + dy * dy);
      const r = size * s * .5 + .56, rr = r * r;
      const left = max(0, floor(min(x, xx) - r)), top = max(0, floor(min(y, yy) - r));
      const right = min(this.width - 1, floor(max(x, xx) + r));
      const bottom = min(this.height - 1, floor(max(y, yy) + r));
      const alpha = floor(255 * a * min(1, size * s * 1.2));
      for (let j = top; j <= bottom; j++) {
        let p = j * this.width + left;
        for (let i = left; i <= right; i++, p++) {
          const t = unit(((i - x) * dx + (j - y) * dy) * inv);
          const px = i - x - t * dx, py = j - y - t * dy, d = px * px + py * py;
          if (d < rr) this.blend(p, color, alpha * unit(r - Math.sqrt(d)));
        }
      }
    }
    block(x, y, width, height, rgb, a) {
      if (a < .004) return;
      const s = this.scale, x0 = round(x * s), y0 = round(y * s);
      const x1 = min(this.width, x0 + max(1, round(width * s)));
      const y1 = min(this.height, y0 + max(1, round(height * s)));
      for (let j = max(0, y0); j < y1; j++) {
        let p = j * this.width + max(0, x0);
        for (let i = max(0, x0); i < x1; i++, p++) this.blend(p, rgb, a * 255);
      }
    }

    present(c) {
      if (!this.used) return;
      const rows = min(this.height, ceil(this.used / this.width) + 1);
      this.finish(false, rows);
      c.drawImage(this.canvas, 0, 0, this.width, rows, 0, 0, this.length, min(this.room, rows / this.scale));
    }

    show(c, x, length) {
      c.drawImage(this.canvas, 0, 0, this.width, this.height, x, 0, length, this.height / this.scale);
    }
  }

  // The two axes can reuse the same buffers as the theme changes.
  class Strip extends Surface {
    constructor() {
      super();
      this.garden = null;
    }
  }
  const surfaces = [];
  function strip(c, length, room, edge, u) {
    const transform = c.getTransform();
    const scale = Math.fround(min(1.5, Math.hypot(transform.a, transform.b), 1664 / length));
    const index = edge & 1;
    const s = surfaces[index] || (surfaces[index] = new Strip());
    s.start(length, room, scale, Wisp.ink.ease(u / .19));
    s.length = length;
    s.depth = s.height / scale;
    return s;
  }

  Wisp.Surface = Surface;
  Wisp.strip = strip;
})();
