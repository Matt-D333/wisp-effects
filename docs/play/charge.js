// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Charge.cs in seconds. Quick mode uses the public ten-letter practice curve.
// Only the charge page can add pulses. A deletion contributes elapsed time alone.
(() => {
  "use strict";
  const {ease, unit} = Wisp.ink;
  const {min, max, exp, PI} = Math;

  function remaining(level, silence) {
    const reserve = unit((level - .09) / .78);
    return level * (1 - ease((silence - .39 - 1.14 * reserve) / (1.92 + 2.87 * reserve)));
  }
  class Charge {
    constructor() { this.reset(); }
    reset() {
      this.beat = this.phase = this.quick = this.pace = this.run = this.last = 0;
      this.previous = this.stored = this.energy = this.power = 0;
    }
    get armed() { return this.energy >= 9 && this.power >= .062; }
    full(t) {
      this.reset();
      this.quick = 20;
      this.energy = 256;
      this.power = this.stored = this.beat = this.pace = this.run = 1;
      this.last = this.previous = t;
      this.phase = 3.30;
    }
    advance(t, pulses = 0, fast = false) {
      if (t < this.previous || t - this.last >= 6.32) this.reset();
      if (!this.energy && !pulses) return;
      if (t - this.previous > .15 && this.energy) {
        const skipped = t - this.previous - .15;
        this.quick *= exp(-skipped / 1.30);
        this.pace *= exp(-skipped / 2.5);
        this.run *= exp(-skipped / (t - this.last > 1.6 ? 3.1 : 43));
        this.beat *= exp(-skipped / .23);
        this.power = remaining(this.stored, t - this.last);
      }
      const dt = min(.15, max(0, t - this.previous)), quiet = t - this.last;
      this.previous = t;
      this.quick = min(20, this.quick * exp(-dt / 1.30) + pulses);
      const speed = min(1, this.quick / 16.2);
      this.pace += (speed - this.pace) * (1 - exp(-dt / 2.5));
      this.run = min(1, this.run * exp(-dt / (quiet > 1.6 ? 3.1 : 43)) + .0475 * dt * speed);
      this.beat *= exp(-dt / .23);
      if (pulses) {
        this.energy = min(256, this.energy + pulses);
        this.last = t;
        this.beat = min(1, this.beat + .56 * pulses);
      }
      if (fast) {
        this.power = remaining(this.stored, quiet);
        if (pulses) {
          this.stored = this.power = min(1, this.power + .108 * pulses);
          this.energy = 9;
        }
      } else if (pulses || quiet < .2) {
        if (pulses && this.power < .085) this.power = .085;
        const boost = unit((this.pace - .53) / .40), finish = unit((this.run - .69) / .31);
        const target = .19 * min(1, this.quick / 13) + .50 * this.run + .31 * boost * finish;
        if (pulses || target > this.power)
          this.power += (target - this.power) * (1 - exp(-dt / (target > this.power ? .31 : .81)));
        this.stored = this.power;
      } else
        this.power = remaining(this.stored, quiet);
      this.phase += dt * (.58 + 1.06 * this.power);
    }
    spend(t) {
      const value = t < this.previous || t - this.previous > 6.32 || this.energy < 9 ? 0 :
          t - this.last < .2                                                         ? this.power :
                               remaining(this.stored, t - this.last);
      this.reset();
      return value < .062 ? 0 : min(1, value);
    }
  }
  const span = power => .57 + .45 * ease((power - .12) / .88);

  function band(c, id, length, depth, edge, q, phase, beat, u, light, dpi) {
    const show = ease(q / .085) * (edge % 2 ? ease((q - .17) / .32) : 1);
    if (show < .001 || u >= 1) return;
    c.save();
    c.scale(dpi, dpi);
    c.lineCap = "round";
    Wisp.themes[id].rim(c, length / dpi, depth / dpi, edge, q, phase, beat, u, light, show, dpi);
    c.restore();
  }
  function draw(c, w, h, id, frame, light, scale, quiet) {
    const {q, phase, beat, u} = frame;
    if (q < .012) return;
    if (quiet) {
      c.save();
      c.lineWidth = 3;
      c.globalAlpha = unit((.2 + q * .7) * (1 - ease(u)));
      c.strokeStyle = getComputedStyle(document.documentElement).getPropertyValue("--accent");
      c.beginPath();
      c.roundRect(3, 3, max(0, w - 6), max(0, h - 6), 14);
      c.stroke();
      c.restore();
      return;
    }
    const dpi = min(1.17, max(.69, min(w / 820, h / 330))) * scale;
    const depth = min(min(w, h) * .41, 156 * dpi);
    for (let edge = 0; edge < 4; edge++) {
      c.save();
      c.translate(edge === 1 || edge === 2 ? w : 0, edge >= 2 ? h : 0);
      c.rotate(edge * PI / 2);
      const length = edge % 2 ? h : w;
      c.beginPath();
      c.rect(0, 0, length, depth);
      c.clip();
      band(c, id, length, depth, edge, q, phase, beat, u, light, dpi);
      c.restore();
    }
  }

  Wisp.rim = {Charge, span, remaining, band, draw, prepare : Wisp.themes.warlord.prepare};
})();
