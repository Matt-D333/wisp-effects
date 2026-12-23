// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Original hues, labels and recipes come from each desktop artist. Match
// ColourMap in src/Themes/ColourPalette.cs, in sRGB with white held fixed.
(() => {
  "use strict";
  const matches = (a, b) => a.every((v, i) => b[i] === v);
  function hue(h) {
    const t = Math.round(h % 60 * 255 / 60);
    return [[255, t, 0], [255 - t, 255, 0], [0, 255, t], [0, 255 - t, 255],
            [t, 0, 255], [255, 0, 255 - t]][Math.floor(h / 60)];
  }
  function matrix([base, accent], [low, high, strength]) {
    const a = hue(base), b = hue(accent), p = strength / 100;
    const x = a[0] - a[2], y = a[1] - a[2], u = b[0] - b[2], v = b[1] - b[2];
    const det = x * v - y * u, second = hue(high);
    return hue(low).map((value, i) => {
      const one = value - a[2], two = second[i] - b[2];
      const r = p * (one * v - two * y) / det + (1 - p) * .30;
      const g = p * (two * x - one * u) / det + (1 - p) * .59;
      return [r, g, 1 - r - g, 0, 0];
    });
  }
  Wisp.paletteMatrix = matrix;
  const rgb = triplet => "rgb(" + triplet.join(",") + ")";
  const scale = (t, angle, base) => hue(angle).map(n => Math.round(base + t * (n - base)));
  const ramp = ([a, b, strength]) => "linear-gradient(116deg," +
    rgb(scale(strength / 100, a, 150)) + "," + rgb(scale(strength / 100, b, 150)) + ")";
  function filter(id, origin, mix, nodes) {
    const custom = mix && !matches(mix, origin);
    if (custom) document.getElementById(id + "Matrix")
        .setAttribute("values", matrix(origin, mix).flat().join(" ") + " 0 0 0 1 0");
    for (const node of nodes) node.style.filter = custom ? "url(#" + id + "-filter)" : "";
  }

  Wisp.colours = ({$, stop, quiet, outside, theme, update}) => {
    const dialog = $("colours"), canvas = $("paletteArt"), keep = $("keepMix");
    const root = document.documentElement;
    const inputs = ["baseHue", "accentHue", "vibrance"].map($);
    const current = () => inputs.map(control => control.valueAsNumber);
    const favourites = Wisp.palettes($, current, load, matches);
    const states = new Map();
    const active = () => states.get(theme());
    let frame = 0, still = false, pointer = false;
    for (const [key, entry] of Object.entries(Wisp.catalog)) {
      if (!entry.palette) continue;
      const presets = entry.palette.choices.map(([name, ...mix]) => ({name, mix}));
      const origin = presets[0].mix;
      const card = document.querySelector('[data-theme="' + key + '"] img');
      const logo = $("liveArt-filter").cloneNode(true);
      logo.id = key + "-filter";
      logo.firstElementChild.id = key + "Matrix";
      $("liveArt-filter").parentNode.append(logo);
      states.set(key, {origin, presets, card, applied:origin, linked:false});
    }
    const buttons = Array.from(document.querySelectorAll(".colours"));
    const choices = Array.from({length:6}, (_, i) => {
      const button = document.createElement("button");
      button.type = "button";
      button.onclick = () => load(active().presets[i].mix);
      $("swatches").append(button);
      return button;
    });
    function resumeTyping(clicked) {
      if (clicked && !$("live").hidden && matchMedia("(pointer:fine)").matches)
        $("writing").focus({preventScroll:true});
    }
    // Try a preset in place, without stopping a replay or clearing the charge.
    // Custom values and sharing still use the explicit dialog controls.
    const strips = [$("liveSwatches"), $("bookSwatches")];
    for (const strip of strips) {
      choices.forEach((_, i) => {
        const button = document.createElement("button");
        button.type = "button";
        button.onclick = e => {
          const state = active();
          state.applied = state.presets[i].mix;
          show();
          update();
          resumeTyping(e.detail > 0);
        };
        strip.append(button);
      });
    }
    function show() {
      const state = active(), entry = Wisp.catalog[theme()];
      const title = entry.title + " colours";
      for (const button of buttons) {
        button.hidden = !state;
        button.title = title;
        button.setAttribute("aria-label", title);
        if (state) button.querySelector("i").style.background = ramp(state.applied);
      }
      for (const strip of strips) {
        strip.hidden = !state;
        if (!state) continue;
        const selected = state.presets.findIndex(p => matches(p.mix, state.applied));
        state.presets.forEach(({name, mix}, i) => {
          const button = strip.children[i];
          button.title = name;
          button.setAttribute("aria-label", name);
          button.setAttribute("aria-pressed", i === selected);
          button.style.setProperty("--ramp", ramp(mix));
          button.tabIndex = i === Math.max(selected, 0) ? 0 : -1;
        });
      }
      const rootProps = ["--accent", "--tone", "--wash", "--sheet"];
      for (const prop of rootProps) root.style.removeProperty(prop);
      // Leave the writing field, its selection and the player controls
      // out of the SVG filter. Each card keeps its own mix between visits.
      const {origin, applied} = state || {};
      if (state) filter(theme(), origin, applied, [state.card]);
      filter("liveArt", origin, applied, [$("land"), $("ink"), $("rim")]);
      if (quiet()) $("rim").style.filter = "";
      filter("film", origin, applied, [$("frame")]);
      if (!state || matches(applied, origin)) return;
      // Reserve contrast for buttons and labels even at pure blue.
      const [a, b, strength] = applied, light = root.classList.contains("light");
      const wash = scale(strength / 100, a, 132);
      const tone = scale(strength / 100, b, 149);
      const readable = colour => rgb(colour.map(n => Math.round(light ? .36 * n : 173 + .32 * n)));
      root.style.setProperty("--accent", readable(wash));
      root.style.setProperty("--tone", readable(tone));
      root.style.setProperty("--wash", wash.join(","));
      root.style.setProperty("--sheet", rgb(wash.map(n => Math.round(light ? 247 + .03 * n : 15 + .055 * n))));
    }
    function read(id, options) {
      if (dialog.open) dialog.close();
      const state = states.get(id);
      if (!state) return;
      // Only these three numeric controls can be restored from a bookmark.
      const hit = /^colours=(\d{1,3})-(\d{1,3})-(\d{1,3})$/.exec(options);
      const values = hit && hit.slice(1).map(Number);
      state.linked = !!values && values[0] < 360 && values[1] < 360 && values[2] <= 100;
      state.applied = state.linked ? values : state.origin;
      if (id === theme()) show();
    }
    const suffix = () => active()?.linked ? "?colours=" + active().applied.join("-") : "";

    function adjust() {
      const mix = current(), {origin, presets} = active();
      filter("preview", origin, mix, [canvas]);
      const index = presets.findIndex(option => matches(mix, option.mix));
      $("colourName").textContent = favourites.sync(mix) || presets[index]?.name || "Your mix";
      choices.forEach((button, i) => button.setAttribute("aria-pressed", i === index));
      inputs.forEach((input, i) => {
        const value = mix[i] + (i === 2 ? "%" : "°");
        input.nextElementSibling.textContent = value;
        input.setAttribute("aria-valuetext", value);
        input.style.setProperty("--thumb", rgb(i === 2 ? scale(mix[2] / 100, mix[0], 150) : hue(mix[i])));
      });
      inputs[2].style.setProperty("--track", "linear-gradient(90deg,#888," + rgb(hue(mix[0])) + ")");
    }
    function load(values) {
      inputs.forEach((input, i) => input.value = values[i]);
      adjust();
    }
    function hint() {
      $("mixHint").textContent = keep.checked
        ? "Apply, then name a bookmark to keep this mix."
        : "Use the same numbers in Wisp for Windows.";
    }
    for (const input of inputs) input.oninput = adjust;
    keep.onchange = hint;

    // One small slice of the actual charge artwork. No cues, media or
    // timers are needed for the static preview.
    let last = 0;
    function draw(seconds) {
      const c = canvas.getContext("2d"), w = canvas.width, h = canvas.height;
      c.clearRect(0, 0, w, h);
      c.save();
      c.translate(w, h);
      c.rotate(Math.PI);
      Wisp.rim.band(c, theme(), w, h, 2, 1, 3.3 + seconds, .7, 0, false, 1.12);
      c.restore();
    }
    function tick(now) {
      frame = 0;
      if (!dialog.open || outside() || still || quiet()) return;
      if (now - last > 32) {
        last = now;
        draw(now / 1000);
      }
      frame = requestAnimationFrame(tick);
    }
    function motion() {
      cancelAnimationFrame(frame);
      frame = 0;
      if (!dialog.open) return;
      $("colourMotion").hidden = quiet();
      $("colourMotion").textContent = still ? "Play" : "Pause";
      $("colourMotion").setAttribute("aria-label", $("colourMotion").textContent + " colour preview");
      if (!outside() && !quiet() && !still) frame = requestAnimationFrame(tick);
    }
    $("colourMotion").onclick = () => {
      still = !still;
      motion();
    };
    for (const button of buttons) {
      button.onclick = e => {
        stop();
        pointer = e.detail > 0;
        const entry = Wisp.catalog[theme()], state = active();
        $("colourTitle").textContent = entry.title + " colours";
        choices.forEach((choice, i) => {
          const {name, mix} = state.presets[i];
          choice.textContent = name;
          choice.style.setProperty("--ramp", ramp(mix));
        });
        entry.palette.labels.forEach((label, i) => inputs[i].previousElementSibling.textContent = label);
        keep.checked = state.linked;
        favourites.begin(theme());
        hint();
        load(state.applied);
        draw(0);
        dialog.showModal();
        motion();
      };
    }
    $("applyColours").onclick = () => {
      favourites.commit();
      active().applied = current();
      active().linked = keep.checked;
      show();
      update();
      dialog.close();
      resumeTyping(pointer);
    };
    $("dismissColours").onclick = () => dialog.close();
    dialog.onclose = () => {
      motion();
      if (!dialog.open) favourites.end();
    };
    return {show, read, suffix, motion};
  };
})();
