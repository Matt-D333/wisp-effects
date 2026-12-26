// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Page integration. Only the textarea emits live input. The renderers receive
// geometry, timing and the current palette, never a key value.
(() => {
  "use strict";
  const $ = id => document.getElementById(id);
  const all = selector => Array.from(document.querySelectorAll(selector));
  const {catalog, ink, rim, sound} = Wisp;
  const root = document.documentElement, field = $("writing"), mirror = $("mirror");
  const stage = $("stage"), brush = $("ink").getContext("2d"), edge = $("rim").getContext("2d");
  const preferQuiet = matchMedia("(prefers-reduced-motion: reduce)");
  const preferLight = matchMedia("(prefers-color-scheme: light)");
  const fine = matchMedia("(pointer: fine)");
  const clock = () => performance.now() / 1000;
  const charge = new rim.Charge();
  const sparks = [];
  const erasures = {
    magic : "turns letters to dust.",
    warlord : "scatters embers and smoke.",
    glitch : "scatters pixels.",
    blossom : "folds the petals away.",
    kaleidoscope : "scatters tiny shards of glass.",
    monsoon : "sends droplets up in two curling jets."
  };
  let theme = "magic", mode = "write", intensity = preferQuiet.matches ? 0 : 1;
  let light = preferLight.matches, pageSet = false;
  let offPage = document.hidden, release = null, lastDraw = null;
  let width = 0, height = 0, frame = 0, salt = 0, removed, composing = false;
  let modifiedEnter = false, compositionFrame = 0, compositionPending = false;
  let meter = -1, phrase, pendingLand = 0;
  const charging = () => mode === "charge";
  const quiet = () => preferQuiet.matches || $("reduce").checked;
  const setIcon = (button, id) => button.querySelector("use").setAttribute("href", "#i-" + id);
  const focusField = () => field.focus({preventScroll : true});
  const soundPart = () => mode === "book" ? gallery.soundPart() : "ink";
  const gallery = Wisp.gallery({
    $,
    sound,
    setIcon,
    theme : () => theme,
    isOpen : () => mode === "book" && !offPage,
    onScene : updateAddress,
    jump : id => chooseMode(id, true)
  });

  const colours = Wisp.colours({
    $, stop, quiet, outside : () => offPage, theme : () => theme,
    update : () => updateAddress(mode === "book" ? $("frame").dataset.scene : null)
  });

  function speak(message) { $("status").textContent = message; }
  function pressed(group, button) {
    for (const item of all("#" + group + " button")) item.setAttribute("aria-pressed", item === button);
  }
  function editable() { return !offPage && mode !== "book" && !document.querySelector("dialog[open]"); }
  function prime() {
    sound.prime(soundPart());
    if (charging())
      sound.prime("charge");
    else if (soundPart() === "charge")
      sound.prime("ink");
  }
  function buttonState() {
    const enabled = sound.enabled;
    const label = enabled ? "Sound on" : "Sound off";
    $("sound").setAttribute("aria-pressed", enabled);
    $("sound").title = enabled ? "Mute" : "Enable sound";
    $("sound").querySelector("span").textContent = label;
    setIcon($("sound"), enabled ? "on" : "off");
    $("listen").setAttribute("aria-pressed", enabled);
    $("listen").textContent = label;
  }

  // Only the layout measurement borrows the value. The mirror is empty
  // between input events. An obscured or missing rectangle is a no-op.
  function cell(index) {
    if (quiet() || index < 0 || index >= field.value.length || field.value[index] === "\n") return null;
    const value = field.value;
    if (index && /[\udc00-\udfff]/.test(value[index])) index--;
    const end = index + (value.codePointAt(index) > 65535 ? 2 : 1);
    return measure(value, (r, node, sheet) => {
      r.setStart(node, index);
      r.setEnd(node, end);
      const box = r.getBoundingClientRect();
      if (!box.height || !box.width) return null;
      const x = box.left - sheet.left + box.width * .48;
      const y = box.top - sheet.top + box.height * .54;
      return {x, y, h : box.height, w : Math.max(4, Math.min(box.height, box.width))};
    });
  }
  function measure(value, visit) {
    // Leave the layout engine its fractional line width. A rounded width can wrap a word early.
    mirror.style.right = (field.offsetWidth - field.clientWidth) + "px";
    const node = document.createTextNode(value);
    mirror.append(node);
    try {
      return visit(document.createRange(), node, field.getBoundingClientRect());
    } finally {
      mirror.replaceChildren();
    }
  }

  // Let the browser finish a move (including word jumps and line wrapping)
  // before we compare the old and new positions. No key is cancelled here.
  const navigation = new Wisp.Navigation();
  let pendingMove = null, measureSelection = false;
  const activeEnd = () => field.selectionDirection === "backward" ? field.selectionStart : field.selectionEnd;

  function clearTravel() {
    pendingMove = null;
    measureSelection = false;
    if (navigation.active()) request();
    navigation.clear();
  }
  function move(e) {
    if (!editable() || quiet() || composing || e.isComposing || e.keyCode === 229 ||
        e.altKey || e.metaKey || !field.value.length)
      return;
    const page = e.key === "PageUp" ? -1 : e.key === "PageDown" ? 1 : 0;
    const edge = e.key === "Home" || e.key === "End";
    if (page ? e.shiftKey || e.ctrlKey : !edge && !/^Arrow(Left|Right|Up|Down)$/.test(e.key)) return;
    pendingMove = {from : pendingMove?.from ?? activeEnd(), page, jump : e.ctrlKey || edge,
                   scroll : field.scrollTop};
    request();
  }
  function measureTravel(now) {
    if (!pendingMove && !measureSelection) return;
    const step = pendingMove;
    pendingMove = null;
    measureSelection = false;
    if (document.activeElement !== field || quiet() || composing) return;
    const left = field.selectionStart, right = field.selectionEnd, end = activeEnd();
    if (step?.page && (step.from !== end || step.scroll !== field.scrollTop))
      navigation.turn(step.page, field.clientWidth, field.clientHeight, now);
    const moved = step && !step.page && step.from !== end;
    if (left === right) navigation.select([], now);
    if (!moved && left === right) return;
    // Supply a measurable glyph even for the final blank line.
    measure(field.value + "\u200b", (r, node, sheet) => {
      function tip(index) {
        if (index < 0 || index >= node.length) return null;
        r.setStart(node, index);
        // At a hard line break Firefox returns the previous line's end
        // for a collapsed range. Chromium can omit a blank row altogether.
        if (index === 0 || node.data[index - 1] === "\n")
          r.setEnd(node, index + 1);
        else
          r.collapse(true);
        const box = r.getClientRects()[0];
        if (!box?.height) return null;
        return {x : box.left - sheet.left, y : box.bottom - sheet.top - 2,
                s : Math.max(.8, Math.min(1.65, box.height / 22))};
      }
      if (moved) navigation.travel(tip(step.from), tip(end), step.jump, now);
      if (left === right) return;
      r.setStart(node, left);
      r.setEnd(node, right);
      const boxes = [];
      for (const b of r.getClientRects()) {
        const top = b.top - sheet.top, bottom = b.bottom - sheet.top;
        if (b.width < .5 || top > field.scrollTop + sheet.height || bottom < field.scrollTop) continue;
        boxes.push({top, bottom, left : b.left - sheet.left, right : b.right - sheet.left});
        if (boxes.length >= 24) break;
      }
      navigation.select(boxes, now, field.selectionDirection === "backward" ? -1 : 1);
    });
  }
  field.addEventListener("select", () => {
    if (editable() && !quiet() && !composing && document.activeElement === field) {
      measureSelection = true;
      request();
    }
  });
  field.addEventListener("pointerdown", clearTravel);
  field.addEventListener("scroll", () => {
    if (navigation.selected) {
      navigation.select([], 0);
      request();
    }
  });

  function size() {
    if (mode === "book") return;
    const w = stage.clientWidth, h = stage.clientHeight;
    if (!w || !h) return;
    const dpi = Math.min(2, window.devicePixelRatio || 1);
    if (w === width && h === height && brush.canvas.width === Math.round(w * dpi)) return;
    width = w;
    height = h;
    for (const ctx of [brush, edge]) {
      const d = ctx === edge ? Math.min(dpi, 1.6) : dpi;
      ctx.canvas.width = Math.round(w * d);
      ctx.canvas.height = Math.round(h * d);
      ctx.setTransform(ctx.canvas.width / w, 0, 0, ctx.canvas.height / h, 0, 0);
    }
    clearTravel();
    sparks.length = 0;
    lastDraw = null;
    removed = null;
    if (charging()) request();
  }

  function paintInk(t) {
    brush.clearRect(0, 0, width, height);
    measureTravel(t);
    if (!sparks.length && !navigation.active()) return;
    const canvas = brush.canvas.getBoundingClientRect(), sheet = field.getBoundingClientRect();
    const dx = sheet.left - canvas.left - field.scrollLeft;
    const dy = sheet.top - canvas.top - field.scrollTop;
    const level = [ .56, 1, 1.17 ][intensity];
    brush.save();
    brush.translate(dx, dy);
    if (navigation.active()) {
      brush.save();
      brush.beginPath();
      brush.rect(field.scrollLeft - 9, field.scrollTop - 9, sheet.width + 18, sheet.height + 18);
      brush.clip();
      navigation.draw(brush, theme, t, intensity, light, field.scrollLeft, field.scrollTop);
      brush.restore();
    }
    for (let i = sparks.length - 1; i >= 0; i--) {
      const p = sparks[i], u = (t - p.born) * 1000 / (p.back ? ink.eraseMS : ink.createMS);
      if (u >= 1) sparks.splice(i, 1);
    }
    for (const [i, p] of sparks.entries()) {
      if (p.y < field.scrollTop || p.y > field.scrollTop + sheet.height) continue;
      const u = (t - p.born) * 1000 / (p.back ? ink.eraseMS : ink.createMS);
      ink.letter(brush, theme, p, u, level * (i === sparks.length - 1 ? 1 : .79), light);
    }
    brush.restore();
  }

  function indicator() {
    const value = Math.round(charge.power * 100);
    if (meter !== value) {
      meter = value;
      $("meter").setAttribute("aria-valuenow", value);
      $("meter").firstElementChild.style.transform = "scaleX(" + charge.power + ")";
    }
    const next = release && !value ? "Released" :
        charge.armed               ? value + "% ready" :
        value                      ? value + "% charging" :
                                     "Type to charge";
    if (next !== phrase) {
      phrase = next;
      $("energy").textContent = next;
      $("meter").setAttribute("aria-valuetext", next);
      updateClear();
    }
    if ($("cast").disabled === charge.armed) $("cast").disabled = !charge.armed;
  }

  function request() {
    if (!frame && editable()) frame = requestAnimationFrame(draw);
  }
  function draw() {
    frame = 0;
    if (!editable()) return;
    const t = clock();
    paintInk(t);
    if (charging()) {
      charge.advance(t, 0, $("quick").checked);
      if (release) {
        release.u = (t - release.time) / rim.span(release.q);
        if (release.u >= 1) release = null;
      }
      edge.clearRect(0, 0, width, height);
      lastDraw = release || {q : charge.power, phase : charge.phase, beat : charge.beat, u : 0};
      if (lastDraw.q > .001) {
        edge.save();
        edge.globalAlpha = 1;
        rim.draw(edge, width, height, theme, lastDraw, light, [ .77, 1, 1.17 ][intensity], quiet());
        edge.restore();
      }
      sound.level(charge.power);
      indicator();
    }
    if (sparks.length || navigation.active() || release || charge.power > .0001)
      request();
    else
      updateClear();
  }

  function resetLive() {
    clearTravel();
    cancelAnimationFrame(frame);
    cancelAnimationFrame(compositionFrame);
    frame = compositionFrame = salt = 0;
    compositionPending = modifiedEnter = false;
    removed = lastDraw = release = null;
    sparks.length = 0;
    charge.reset();
    edge.clearRect(0, 0, width, height);
    brush.clearRect(0, 0, width, height);
    indicator();
  }
  function stop() {
    resetLive();
    gallery.stop();
    sound.stop();
  }
  function updateClear() {
    // Touch users can cancel Full charge even when the editor is empty.
    $("clear").disabled = !field.value && !release && charge.power < .0001;
  }
  function changed() {
    stage.classList.toggle("empty", !field.value);
    updateClear();
  }
  function write(back, location) {
    if (!editable()) return;
    const now = clock();
    if (location) {
      if (sparks.length === 8) sparks.shift();
      sparks.push({...location, back, born : now, salt : salt++ * 29 + 43});
    }
    if (charging() && !back) charge.advance(now, 1, $("quick").checked);
    sound.hit(back ? "back" : "tap", charge.power);
    if (charging() || location) request();
  }
  function cast() {
    if (!editable() || !charging()) return;
    const time = clock();
    if (!charge.armed) {
      speak("Type a little more or choose Full charge.");
      return;
    }
    const power = charge.spend(time);
    if (!power) {
      resetLive();
      sound.stop();
      return;
    }
    // Use the last *visible* phase. Never switch to another pattern when Enter
    // lands between frames. New keys during the tail can start a fresh charge.
    const source = lastDraw && !release && lastDraw.q > .01 ? lastDraw : {q : power, phase : 0, beat : 1};
    release = {...source, time, u : 0};
    sound.level(0);
    sound.hit("cast", power);
    indicator();
    request();
  }

  field.addEventListener("keydown", e => {
    move(e);
    modifiedEnter = e.key === "Enter" && (e.shiftKey || e.ctrlKey || e.altKey || e.metaKey);
    if (!charging() || e.key !== "Enter" || e.isComposing || composing || e.keyCode === 229 ||
        modifiedEnter)
      return;
    e.preventDefault();
    if (!e.repeat) cast();
  });
  field.addEventListener("keyup", () => {
    modifiedEnter = false;
  });
  field.addEventListener("blur", () => {
    clearTravel();
    modifiedEnter = false;
  });
  field.addEventListener("compositionstart", () => {
    clearTravel();
    composing = true;
    removed = null;
  });
  field.addEventListener("compositionend", e => {
    composing = false;
    if (!e.data || !editable()) return;
    compositionPending = true;
    compositionFrame = requestAnimationFrame(() => {
      if (!compositionPending) return;
      compositionPending = false;
      write(false, cell(field.selectionEnd - 1));
    });
  });
  field.addEventListener("beforeinput", e => {
    removed = null;
    if (!editable() || e.isComposing || composing) return;
    const kind = e.inputType || "";
    if (charging() && kind === "insertLineBreak" && !modifiedEnter && e.cancelable) {
      e.preventDefault();
      cast();
    } else if (kind.startsWith("delete")) {
      const back = kind.endsWith("Backward") && field.selectionStart === field.selectionEnd;
      removed = cell(field.selectionStart - (back ? 1 : 0));
    }
  });
  field.addEventListener("input", e => {
    clearTravel();
    changed();
    if (!editable() || e.isComposing || composing) return;
    const kind = e.inputType || "";
    // Some engines emit a final input with an empty inputType. Let the
    // queued composition commit handle that case exactly once.
    if (kind) compositionPending = false;
    if (kind.startsWith("delete")) {
      write(true, removed);
    } else if (kind === "insertText" || kind === "insertReplacementText" ||
               kind === "insertCompositionText" || kind === "insertFromComposition") {
      write(false, cell(field.selectionEnd - 1));
    }
    removed = null;
  });
  $("clear").onclick = () => {
    stop();
    field.value = "";
    changed();
    focusField();
  };
  stage.addEventListener("click", e => {
    if (e.target !== field) focusField();
  });
  $("cast").onclick = () => {
    cast();
    focusField();
  };
  $("gather").onclick = () => {
    if (!charging() || !editable()) return;
    release = lastDraw = null;
    charge.full(clock());
    indicator();
    request();
    focusField();
  };

  function title() {
    const selection = catalog[theme];
    rim.prepare(theme === "warlord" && charging() && !quiet() && !offPage);
    const key = charging() ? "starfall" : "letters";
    $("title").textContent = selection.scenes.find(scene => scene.key === key).name;
    $("discover").hidden = charging();
    $("casting").hidden = !charging();
    $("practice").classList.toggle("busy", charging());
    $("rim").hidden = !charging();
    field.placeholder = charging() ? "Type to charge…" : "Type a few words here…";
    const hint = $("hint");
    const kbd = document.createElement("kbd");
    if (charging()) {
      kbd.textContent = "Enter";
      hint.replaceChildren($("quick").checked ? "Type 10 letters, then press " : "Build up light, then press ",
                           kbd, ".");
    } else {
      kbd.textContent = "Backspace";
      const arrows = document.createElement("kbd");
      arrows.textContent = "← →";
      const extra = document.createElement("span");
      extra.className = "keyHint";
      extra.append(" Try ", arrows, " or Ctrl + arrows.");
      hint.replaceChildren(kbd, " " + erasures[theme], extra);
    }
  }

  function landscape() {
    const token = ++pendingLand;
    const land = $("land");
    const name = "images/" + theme + "-valley.webp";
    if (land.getAttribute("data-owner") === theme) return;
    land.hidden = true;
    land.removeAttribute("data-owner");
    if (mode !== "write") return;
    land.onload = () => {
      if (token !== pendingLand || mode !== "write") return;
      land.setAttribute("data-owner", theme);
      land.hidden = false;
    };
    land.src = Wisp.url(name);
  }
  function updateAddress(scene) {
    const hash = "#" + mode + "/" + theme + (scene ? "/" + scene : "") + colours.suffix();
    if (location.hash === hash) return;
    try {
      history.replaceState(null, "", hash);
    } catch {
      // Some embedded viewers restrict history changes. Playback still works.
    }
  }
  function showView(page, id, scene) {
    const themeChanged = id !== theme;
    if (!themeChanged && page === mode && !(page === "book" && scene)) return;

    stop();
    if (themeChanged) {
      theme = id;
      root.dataset.style = id;
      colours.show();
      pressed("themes", document.querySelector("[data-theme=\"" + id + "\"]"));
      sound.change(id, sound.profile);
    }
    if (mode !== page) {
      if (mode === "book") gallery.unload();
      mode = page;
      root.dataset.page = page;
      const book = mode === "book";
      $("live").hidden = book;
      $("book").hidden = !book;
      $("skip").href = book ? "#play" : "#writing";
      $("skip").textContent = book ? "Skip to player" : "Skip to writing";
      pressed("modes", document.querySelector("nav [data-page=\"" + page + "\"]"));
    }
    title();
    landscape();
    fitWritingSpace();
    if (mode === "book") {
      gallery.show(scene);
    } else {
      updateAddress();
      size();
    }
    prime();
    if (themeChanged) speak(catalog[theme].title);
  }
  function chooseMode(id, refocus) {
    showView(id, theme);
    if (refocus) {
      if (id === "book")
        $("play").focus({preventScroll : true});
      else
        focusField();
    }
    if (id !== "book" && stage.getBoundingClientRect().top < 0) stage.scrollIntoView({block : "center"});
  }
  $("skip").onclick = e => {
    e.preventDefault();
    $(mode === "book" ? "play" : "writing").focus();
  };
  $("discover").onclick = () => chooseMode("charge", true);
  for (const button of all("#themes button")) {
    button.onclick = e => {
      showView(mode, button.dataset.theme);
      if (mode !== "book" && e.detail > 0 && fine.matches) focusField();
    };
  }
  for (const button of all("#modes button")) {
    button.onclick = e => chooseMode(button.dataset.page, e.detail > 0 && fine.matches);
  }

  // Keep native Tab/Enter/Space. Arrows work only inside the corresponding
  // control group. Never intercept editor navigation or desktop shortcuts.
  for (const id of ["themes", "modes", "scenes", "mix", "intensity", "liveSwatches", "bookSwatches"]) {
    $(id).addEventListener("keydown", e => {
      if (e.shiftKey || e.altKey || e.metaKey || e.ctrlKey || e.isComposing) return;
      const step = {ArrowLeft : -1, ArrowRight : 1, ArrowUp : -1, ArrowDown : 1}[e.key];
      if (!step && e.key !== "Home" && e.key !== "End") return;
      const items = all("#" + id + " button"), index = items.indexOf(e.target);
      if (index < 0) return;
      e.preventDefault();
      let next = e.key === "Home" ? 0 : e.key === "End" ? items.length - 1 :
                 (index + step + items.length) % items.length;
      if (id === "themes" && (e.key === "ArrowDown" || e.key === "ArrowUp")) {
        const center = button => button.offsetLeft + button.offsetWidth / 2;
        const here = items[index];
        let distance = Infinity;
        items.forEach((item, i) => {
          const dx = Math.abs(center(item) - center(here));
          if (item.offsetTop !== here.offsetTop && dx < distance) {
            distance = dx;
            next = i;
          }
        });
      }
      items[next].focus();
      items[next].click();
    });
  }

  function toggleSound() {
    $("notice").hidden = true;
    $("notice").textContent = "";
    if (!sound.enabled && +$("gain").value === 0) {
      $("gain").value = 35;
      updateVolume();
    }
    sound.setEnabled(!sound.enabled);
    buttonState();
    prime();
  }
  sound.onError = () => {
    buttonState();
    $("notice").textContent =
        "Audio is unavailable in this browser. The effects still work with sound off.";
    $("notice").hidden = false;
  };
  $("sound").onclick = e => {
    toggleSound();
    if (mode !== "book" && e.detail > 0 && fine.matches) focusField();
  };
  $("listen").onclick = toggleSound;
  function updateVolume() {
    const n = +$("gain").value;
    $("percent").value = n + "%";
    sound.setVolume(n / 100);
    prime();
  }
  $("gain").oninput = updateVolume;
  for (const b of all("#mix button"))
    b.onclick = () => {
      pressed("mix", b);
      const profile = b.dataset.mix;
      $("mixNote").textContent = {
        mist : "Soft, airy keystrokes and a gentle release.",
        veil : "Brighter taps with a fuller release.",
        halo : "Slower, more widely spaced notes."
      }[profile];
      sound.change(theme, profile);
      prime();
    };
  for (const id of ["pointerAudio", "shortcutAudio"])
    $(id).onchange = () => {
      sound.stop();
      prime();
    };
  function setIntensity(value) {
    intensity = value;
    pressed("intensity", $("intensity").children[value]);
  }
  for (const b of all("#intensity button")) b.onclick = () => setIntensity(+b.dataset.level);
  function motion() {
    stop();
    if (preferQuiet.matches) $("reduce").checked = true;
    $("reduce").disabled = preferQuiet.matches;
    root.classList.toggle("quiet", quiet());
    colours.show();
    colours.motion();
  }
  preferQuiet.onchange = () => {
    $("reduce").checked = preferQuiet.matches;
    motion();
  };
  $("reduce").onchange = motion;
  $("quick").onchange = () => {
    resetLive();
    title();
  };
  function paper(value) {
    light = value;
    root.classList.toggle("light", value);
    colours.show();
    $("light").title = value ? "Use dark page" : "Use light page";
    $("light").setAttribute("aria-label", $("light").title);
    setIcon($("light"), value ? "night" : "sun");
  }
  $("light").onclick = e => {
    pageSet = true;
    paper(!light);
    if (mode !== "book" && e.detail > 0 && fine.matches) focusField();
  };
  preferLight.onchange = () => {
    if (!pageSet) paper(preferLight.matches);
  };
  for (const [trigger, name] of [[ "tune", "settings" ], [ "guide", "about" ]]) {
    const dialog = $(name), opener = $(trigger);
    let clicked = false;
    opener.onclick = e => {
      clicked = e.detail > 0;
      stop();
      dialog.showModal();
    };
    dialog.onclick = e => {
      if (e.target.closest(".close")) dialog.close();
    };
    dialog.onclose = () => {
      if (clicked && document.activeElement === opener && !dialog.open && mode !== "book" && fine.matches)
        focusField();
    };
  }

  document.addEventListener("keydown", e => {
    if (e.key === "Escape" && !e.isComposing) {
      stop();
      speak("Effects stopped.");
    }
  });
  function leave() {
    offPage = true;
    colours.motion();
    rim.prepare(false);
    stop();
    sound.allow(false);
  }
  function enter() {
    if (document.hidden) return;
    offPage = false;
    colours.motion();
    sound.allow(true);
    rim.prepare(theme === "warlord" && charging() && !quiet());
  }
  window.addEventListener("blur", leave);
  window.addEventListener("focus", enter);
  document.addEventListener("visibilitychange", () => document.hidden ? leave() : enter());
  window.addEventListener("pagehide", () => {
    leave();
    field.value = "";
    changed();
    gallery.unload();
  });
  window.addEventListener("pageshow", e => {
    if (e.persisted) {
      field.value = "";
      changed();
      if (mode === "book") gallery.show();
    }
    enter();
  });
  // Direct links name a page, theme and scene. Only an explicit choice can
  // add three colour numbers. Names, writing and audio stay off the URL.
  function openView() {
    const [path, options = ""] = location.hash.slice(1).split(/\?(.*)/s);
    const [page, id, key] = path.split("/");
    const view = page === "index" ? "book" : page;
    if (!["write", "charge", "book"].includes(view)) return;
    if (Object.hasOwn(catalog, id)) colours.read(id, options);
    showView(view, id && Object.hasOwn(catalog, id) ? id : theme, key);
  }
  window.addEventListener("hashchange", openView);

  // A touch keyboard can shrink the visible area independently of the
  // layout viewport. Make room for the controls without moving the caret.
  function fitWritingSpace() {
    const view = window.visualViewport;
    const focused = document.activeElement === field;
    if (fine.matches || !editable() || !view || view.scale !== 1 || innerWidth > 790 ||
        view.height > 520) {
      stage.classList.remove("compact");
      stage.style.removeProperty("--editor-room");
      return;
    }
    if (!focused) return;
    const bar = $("practice");
    const pinned = document.querySelector("header.online .project-bar")?.offsetHeight || 0;
    const room = Math.max(152, Math.floor(view.height - bar.offsetHeight - pinned - 16));
    stage.classList.add("compact");
    stage.style.setProperty("--editor-room", room + "px");
    const top = stage.getBoundingClientRect().top - view.offsetTop;
    if (top < pinned || bar.getBoundingClientRect().bottom > view.offsetTop + view.height)
      window.scrollBy(0, top - pinned - 8);
  }
  if (window.visualViewport) {
    visualViewport.addEventListener("resize", fitWritingSpace);
    field.addEventListener("focus", fitWritingSpace);
  }
  new ResizeObserver(size).observe(stage);
  window.addEventListener("resize", size);
  field.value = "";
  $("land").setAttribute("data-owner", "magic");
  changed();
  setIntensity(intensity);
  motion();
  paper(light);
  title();
  size();
  openView();
  field.disabled = false;
  document.querySelector("main").removeAttribute("aria-busy");
  if (mode !== "book" && fine.matches && !document.hidden) focusField();
})();
