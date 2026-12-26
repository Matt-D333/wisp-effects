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

    // Same release envelope as ReleaseShape.cs. Only the strip painted
    // by Wisp is moved. Read from the inside out, before conversion to RGBA.
    peel(edge, q, phase, u) {
      if (u <= 0) return;
      const {width, height, scale, pixels} = this;
      const {ease} = Wisp.ink;
      const open = ease(u / .070), lift = ease((u - .012) / .161);
      const power = ease((q - .12) / .69), drift = ease((u - .115) / .47);
      const strength = .29 + .71 * power;
      const reach = min(height * .265, scale * 45) * strength * (lift * .64 + drift * .36);
      const span = min(width * .135, scale * (edge % 2 ? 95 : 155) *
        (.43 + .57 * power) * (.57 + .60 * lift + .41 * drift));
      const sweep = phase * .54 + edge * 2.28, parting = strength * ease((u - .054) / .199);
      const veil = min(height * .14, scale * (2 + strength * (7 + 17 * drift)));
      const soft = min(height * .12, scale * (7 + 8 * strength));
      if (!this.foot || this.foot.length < height) {
        this.foot = new Uint16Array(this.canvas.height);
        this.tip = new Uint16Array(this.canvas.height);
      }
      const {foot, tip} = this, free = ease(u / .059);
      for (let j = 0; j < height; j++) {
        foot[j] = round(256 - 256 * free * (1 - ease((j - veil * .15) / veil)));
        tip[j] = round(256 - 256 * open * (1 - ease((height - j - 1) / soft)));
      }
      for (let i = 0; i < width; i++) {
        const s = (i + .5) / scale, distance = min(i, width - 1 - i);
        const curl = 1 - ease(distance / (1.7 * span));
        const wave = .5 + .28 * Math.sin(s * .015 + sweep - u * 5.1)
                        + .16 * Math.sin(s * .024 - sweep * 1.6 + u * 3.6)
                        + .06 * Math.sin(s * .053 + sweep * 2.5 - u * 5);
        const offset = reach * (.07 + 1.33 * wave * wave + .86 * curl);
        const end = 1 - open * (1 - ease(distance / span));
        const gap = parting * ease((.54 + drift * .065 - wave) / .37);
        const gain = round(256 * end * (1 - gap * .88));
        const whole = floor(offset), part = round((offset - whole) * 256);
        let out = (height - 1) * width + i, src = out - whole * width, a = pixels[src];
        for (let d = height - 1, j = d - whole; j >= 0; --j, --d, out -= width) {
          src -= width;
          const b = j === 0 ? 0 : pixels[src];
          if (a | b) {
            const weight = (gain * tip[d] + 128) >> 8;
            const x = (weight * (256 - part) * foot[j] + 32768) >> 16;
            const y = j === 0 ? 0 : (weight * part * foot[j - 1] + 32767) >> 16;
            const redBlue = (imul(a & rb, x) + imul(b & rb, y) + 0x800080) >>> 8;
            const alphaGreen = imul(a >>> 8 & rb, x) + imul(b >>> 8 & rb, y) + 0x800080;
            pixels[out] = alphaGreen & 0xff00ff00 | redBlue & rb;
          } else pixels[out] = 0;
          a = b;
        }
        for (; out >= 0; out -= width) pixels[out] = 0;
      }
      this.used = width * height;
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

  // Letter effects use a 22-unit cell in both renderers. A taller tile
  // above a deletion gives airborne droplets and petals room to settle.
  // Reuse one tile per action so fast alternation never resizes a canvas.
  function letterTile(half, top, eraseHalf, paint) {
    let writing, erasing;
    return function(c, p, u, a, _rise, light) {
      const scale = p.h / 22;
      if (scale <= 0 || a < .004) return;
      const s = p.back ? (erasing ||= new Surface()) : (writing ||= new Surface());
      const x = p.back ? eraseHalf : half, y = p.back ? 43 : top, extra = p.back ? 16 : 0;
      s.start(x * 2, y * 2, min(4, max(2, ceil(scale))));
      paint(s, x, y + extra, p.w / scale, p.salt, !p.back, u, a, light);
      c.translate(p.x - x * scale, p.y - (y + extra) * scale);
      c.scale(scale, scale);
      s.present(c);
    };
  }

  Wisp.letterTile = letterTile;
  Wisp.Surface = Surface;
  Wisp.strip = strip;
})();
