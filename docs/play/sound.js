// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Audio is lazy even with file://. A decoded bank is inert. Only a current
// gesture may play it. Late loads never schedule a missed keystroke or cast.
(() => {
  "use strict";
  const {ease} = Wisp.ink;
  const offsets = [ 0, .25, .5, .75, 1, 1.25, 1.625, 2, 6, 10, 14, 16, 18 ];
  const requested = new Map();
  const cache = new Map();
  const voices = new Set();
  const beds = [];
  const maxCached = 6;
  let enabled = false, volume = .35, mix = "mist", theme = "magic";
  let ctx, master, pendingSuspend, starting, generation = 0, allowed = true;
  let lastKey = -1, nextKey = 0, lastBack = -1, castUntil = 0, previous = 0, motif = 0;
  let onError = () => {};

  const cueTags = [
    "click", "lightning", "drag", "selection", "transfer", "paste", "rewind", "seal", "rift", "portal"
  ];

  function key(part) {
    const prefix = theme === "magic" && part !== "cues" ? mix + "-" : "";
    return theme + "/" + prefix + part;
  }

  // A tiny wrapper replaces fetch(), which has different file-origin rules
  // across browsers. Paths are made exclusively from the fixed catalogue.
  Wisp.bank = (name, text) => {
    const pending = requested.get(name);
    if (!pending || pending.started) return;
    pending.started = true;
    let raw;
    try {
      raw = atob(text);
    } catch (error) {
      pending.reject(error);
      return;
    }
    const bytes = new Uint8Array(raw.length);
    for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i);
    ctx.decodeAudioData(bytes.buffer)
        .then(buffer => {
          const seconds = name.endsWith("ink") ? 2 : name.endsWith("charge") ? 16 : 6;
          if (Math.abs(buffer.duration - seconds) > .02) throw Error("Unexpected bank length");
          cache.set(name, buffer);
          // An old decode may finish after the new theme. Never let it evict
          // the active bed, or an existing loop could miss its fade to zero.
          if (cache.size > maxCached) {
            const active = new Set([ "ink", "charge", "cues" ].map(key));
            for (const id of cache.keys()) {
              if (!active.has(id)) {
                cache.delete(id);
                break;
              }
            }
          }
          pending.resolve();
        })
        .catch(pending.reject);
  };

  function load(part) {
    const name = key(part);
    if (cache.has(name)) {
      const found = cache.get(name);
      cache.delete(name);
      cache.set(name, found);
      return Promise.resolve();
    }
    if (requested.has(name)) return requested.get(name).done;
    let resolve, reject;
    const done = new Promise((ok, bad) => {
                   resolve = ok;
                   reject = bad;
                 }).finally(() => requested.delete(name));
    requested.set(name, {resolve, reject, done});
    if (Wisp.embedded) {
      try {
        Wisp.bank(name, Wisp.embedded("media/" + name + ".js"));
      } catch (error) {
        reject(error);
      }
    } else {
      const script = document.createElement("script");
      script.src = "play/media/" + name + ".js";
      script.onload = () => {
        if (requested.has(name) && !requested.get(name).started) reject(Error("Empty bank"));
        script.remove();
      };
      script.onerror = () => {
        script.remove();
        reject(Error("Missing audio"));
      };
      document.head.append(script);
    }
    return done;
  }

  function fail(token) {
    if (token !== generation || !enabled) return;
    enabled = false;
    stop();
    onError();
  }

  function prime(part) {
    if (!enabled || !volume || !allowed || !part) return;
    const token = generation;
    return load(part).catch(() => fail(token));
  }

  // A suspend may still be pending when a new input event arrives. Reconcile
  // with the most recent request after each browser state change.
  let awake = false;
  function requestWake(wanted) {
    awake = wanted;
    if (!ctx || starting || ctx.state === "closed") return;
    if (wanted === (ctx.state === "running")) return;
    const token = generation;
    starting = (wanted ? ctx.resume() : ctx.suspend())
                   .then(
                       () => {
                         starting = null;
                         if (wanted !== awake) requestWake(awake);
                       },
                       () => {
                         starting = null;
                         if (wanted !== awake)
                           requestWake(awake);
                         else if (wanted)
                           fail(token);
                       });
  }

  function idle() {
    clearTimeout(pendingSuspend);
    if (voices.size || !ctx) return;
    pendingSuspend = setTimeout(() => {
      if (!voices.size) requestWake(false);
    }, 240);
  }

  function detach(box) {
    box.voice.onended = null;
    box.voice.stop();
    box.voice.disconnect();
    box.amp.disconnect();
    voices.delete(box);
  }

  function stop() {
    generation++;

    clearTimeout(pendingSuspend);
    for (const box of voices) detach(box);
    beds.length = 0;
    lastKey = lastBack = -1;
    nextKey = castUntil = 0;
    requestWake(false);
  }

  function setEnabled(on) {
    stop();
    enabled = on;
    if (!on) return;
    try {
      if (!ctx) {
        ctx = new AudioContext({latencyHint : "interactive"});
        master = ctx.createGain();
        master.connect(ctx.destination);
      }
      master.gain.value = volume;
      requestWake(true);
      idle();
    } catch {
      fail(generation);
    }
  }

  function setVolume(n) {
    volume = n;
    if (master) master.gain.value = n;
    if (!n) stop();
  }

  function change(id, profile) {
    stop();
    theme = id;
    mix = profile;
  }

  function allow(value) {
    allowed = value;
    if (!value) stop();
  }

  const ready = () => enabled && volume && allowed && !document.hidden;
  function play(part, id, gain, rate, slot, loop = false) {
    const buffer = cache.get(key(part));
    if (!buffer || gain < .0001 && !loop) return null;
    for (const old of voices)
      if (old.slot === slot) detach(old);
    const start = part === "cues" ? id * .6 : offsets[id] - (part === "charge" ? 2 : 0);
    const length = part === "cues" ? .6 : offsets[id + 1] - offsets[id];
    if (theme !== "magic" && !loop && part !== "cues" && mix !== "mist") {
      gain *= part === "charge" ? .47 : .99;
      rate *= mix === "veil" ? 1.04 : .89;
    }
    clearTimeout(pendingSuspend);
    requestWake(true);
    const voice = ctx.createBufferSource(), amp = ctx.createGain();
    const box = {voice, amp, slot};
    voice.buffer = buffer;
    voice.playbackRate.value = rate;
    amp.gain.value = gain;
    voice.connect(amp).connect(master);
    voice.onended = () => {
      voice.disconnect();
      amp.disconnect();
      voices.delete(box);
      idle();
    };
    voices.add(box);
    if (loop) {
      voice.loopStart = start;
      voice.loopEnd = start + length;
      voice.loop = true;
      voice.start(0, start);
    } else {
      voice.start(0, start, length);
    }
    return box;
  }

  function hit(kind, power = 0) {
    if (!ready()) return;
    const part = kind === "cast" ? "charge" : kind === "tap" || kind === "back" ? "ink" : "cues";
    if (!cache.has(key(part))) {
      prime(part);
      return;
    }
    // The audio clock freezes during idle suspend. Real elapsed time still
    // counts toward the next stroke, especially with Halo's long quiet gaps.
    const now = performance.now() / 1000, soft = mix === "mist", random = Math.random;
    const [tap, erase, , rush, body, accent] = Wisp.catalog[theme].gains;
    if (kind === "cast" && power > 0) {
      castUntil = now + .42;
      play(part, 10, rush * (soft ? .073 + .147 * power : .32 + .36 * power), 1.08 - .08 * power, 7);
      play(part, 11, body * (soft ? .178 : .64) * ease((power - .15) / .82), 1.035 - .035 * power, 8);
    } else if (kind === "back" && now - lastBack >= (soft ? .395 : .36)) {
      lastBack = now;
      const i = 5 + (++motif & 1);
      play(part, i, erase * (soft ? .099 : .125), .958 + random() * .084, i);
    } else if (kind === "tap" && now >= nextKey) {
      const rest = Math.min(1, (now - lastKey) / .31);
      lastKey = now;
      nextKey = now + (soft ? .096 + random() * .036 : mix === "halo" ? .36 + random() * .22 : .081);
      previous = (previous + 1 + Math.floor(random() * 4)) % 5;
      const gain =
          (.054 + rest * .023 + power * .014) * (.91 + random() * .18) * (soft ? .66 + .27 * rest : 1);
      play(part, previous, gain * tap, .97 + random() * .06, ++motif % 5);
    } else if (part === "cues" && now >= castUntil) {
      const i = cueTags.indexOf(kind);
      if (i >= 0)
        play(
            part, i, accent * (soft ? .53 : 1) * (.29 + random() * .06), .971 + random() * .058,
            i >= 4 && i <= 8 ? 10 : 9);
    }
  }

  function level(v) {
    if (!ready() || (!beds.length && !cache.has(key("charge")))) return;
    if (!beds.length && v > .095) {
      for (let i = 7; i <= 9; i++) beds.push(play("charge", i, 0, 1, "bed" + i, true));
    }
    if (!beds.length) return;
    const factor = Wisp.catalog[theme].gains[2] *
        (mix === "mist"                          ? .68 :
             mix === "halo" && theme !== "magic" ? 1.07 :
                                                   1);
    const balance =
        [ .103 * ease((v - .095) / .56), .085 * ease((v - .34) / .59), .067 * ease((v - .68) / .32) ];
    beds.forEach((box, i) => {
      box.amp.gain.setTargetAtTime(factor * balance[i], ctx.currentTime, v > .1 ? .075 : .04);
    });
    if (v <= .095) {
      const closing = beds.splice(0);
      for (const box of closing) box.voice.stop(ctx.currentTime + .16);
    }
  }

  Wisp.sound = {
    setEnabled,
    setVolume,
    change,
    allow,
    prime,
    hit,
    level,
    stop,
    ready,
    get enabled() { return enabled; },
    get profile() { return mix; },
    set onError(fn) { onError = fn; }
  };
})();
