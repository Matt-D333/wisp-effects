// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// The directory version loads relative files. The one-file edition provides
// Wisp.embedded(), keyed with the very same asset names.
(() => {
  "use strict";
  Wisp.url = path => {
    if (!Wisp.embedded) return "play/" + path;
    const type = path.endsWith(".webm") ? "video/webm" : "image/webp";
    return "data:" + type + ";base64," + Wisp.embedded(path);
  };
  // Compact labels and cue timings follow the stable media key. Display
  // order and full action names come from the same catalogue as Windows.
  const actions = {
    letters:   {hint: "Type / Delete", live: "write", sound: "ink"},
    starfall:  {hint: "Type + Enter", live: "charge", sound: "charge"},
    selection: {hint: "Select text", toggle: "pointerAudio", at: 21},
    hud:       {hint: "Move mouse"},
    click:     {hint: "Click", toggle: "pointerAudio"},
    drag:      {hint: "Drag", toggle: "pointerAudio", at: 12},
    lightning: {hint: "Scroll", toggle: "pointerAudio"},
    portal:    {hint: "Switch screens", toggle: "pointerAudio"},
    transfer:  {hint: "Ctrl + C / V", toggle: "shortcutAudio"},
    rewind:    {hint: "Ctrl + Z", toggle: "shortcutAudio"},
    seal:      {hint: "Ctrl + S", toggle: "shortcutAudio"},
    rift:      {hint: "Alt + Tab", toggle: "shortcutAudio"},
    taskbar:   {hint: "Taskbar"}
  };

  Wisp.gallery = ({$, sound, setIcon, theme, isOpen, jump, onScene}) => {
    let index = 0, epoch = 0, playing = false, paused = false, loop = false, tour = false;
    let tick = 0, last = -1;
    const list = $("scenes"), frame = $("frame"), button = $("play");
    const current = () => Wisp.catalog[theme()].scenes[index];
    const action = () => actions[current().key];
    const path = ext => "media/" + theme() + "/" + current().key + "." + ext;
    if (Wisp.embedded && document.readyState === "loading") {
      const controls = [button, $("loop"), $("tour")];
      for (const item of controls) item.disabled = true;
      document.addEventListener("DOMContentLoaded", () => {
        for (const item of controls) item.disabled = false;
      }, {once : true});
    }
    const selected = [];
    let film = $("film"), still = $("still");

    for (const [i, scene] of Wisp.catalog[theme()].scenes.entries()) {
      const row = document.createElement("button");
      const n = document.createElement("span"), name = document.createElement("span");
      const trigger = document.createElement("span");
      n.className = "id";
      n.textContent = String(i + 1).padStart(2, "0");
      n.setAttribute("aria-hidden", "true");
      trigger.className = "trigger";
      row.dataset.key = scene.key;
      trigger.textContent = actions[scene.key].hint;
      row.append(n, name, trigger);
      row.onclick = e => {
        choose(i);
        if (e.detail > 0 && frame.getBoundingClientRect().top < -30)
          frame.scrollIntoView({block : "start"});
      };
      selected.push({row, name});
      list.append(row);
    }

    function soundPart() {
      const {sound, toggle} = action();
      return sound || (toggle && $(toggle).checked ? "cues" : null);
    }

    // Quiet, optional Web Audio follows the movie clock. The WebMs have
    // no audio tracks. An interrupted or late replay cannot trigger cues.
    function sync(token) {
      if (token !== epoch || !playing || !isOpen()) return;
      const n = Math.floor(film.currentTime * 60);
      const cue = (at, event) => {
        if (last < at && n >= at && n - at < 8) sound.hit(event, event === "cast" ? 1 : 0);
      };
      if (n !== last && sound.ready() && soundPart()) {
        if (action().sound === "charge") {
          // SpellPreview.Draw() sets the bed from elapsed time and emits
          // one keystroke per 12 frames before releasing on frame 151.
          sound.level(n >= 151 ? 0 : Math.min(1, n / (60 * 1.82)));
          if (n >= 12 && n < 130) cue(n - n % 12, "tap");
          cue(151, "cast");
        } else if (action().sound === "ink") {
          for (let j = 0; j < 6; j++) {
            cue(8 + j * 10, "tap");
            cue(92 + j * 8, "back");
          }
        } else {
          cue(action().at || 0, current().key);
          if (current().key === "transfer") cue(54, "paste");
        }
      }
      last = n;
      tick = requestAnimationFrame(() => sync(token));
    }

    function flags() {
      $("loop").setAttribute("aria-pressed", loop);
      $("tour").setAttribute("aria-pressed", tour);
    }

    function label(state) {
      playing = state === "Pause";
      paused = state === "Resume";
      button.querySelector("span").textContent = state;
      setIcon(button, playing ? "pause" : state === "Replay" ? "replay" : "play");
    }

    function dropVideo() {
      epoch++;
      cancelAnimationFrame(tick);
      last = -1;
      sound.stop();
      if (film.hasAttribute("src")) {
        film.onended = film.onerror = film.onplaying = null;
        film.pause();
        film.removeAttribute("src");
        film.load();
      }
      film.hidden = true;
      still.hidden = false;
      label("Play");
    }

    function stop() {
      loop = tour = false;
      flags();
      if (playing || paused || film.hasAttribute("src")) dropVideo();
    }

    function unload() {
      stop();
      still.onerror = null;
      still.removeAttribute("src");
    }

    function failure(message) {
      stop();
      $("mediaError").hidden = false;
      $("mediaError").textContent = message;
    }

    async function play() {
      if (!isOpen()) return;
      dropVideo();
      const token = epoch, player = film.cloneNode(false);
      film.replaceWith(player);
      film = player;
      player.muted = true;
      $("mediaError").hidden = true;
      label("Pause");
      const failed = () => {
        if (token === epoch)
          failure("Clip unavailable. You can still try the live effects in Write and Charge.");
      };
      player.onerror = failed;
      player.onplaying = () => {
        if (token !== epoch || !isOpen() || !playing) return;
        player.hidden = false;
        still.hidden = true;
        cancelAnimationFrame(tick);
        sync(token);
      };
      player.onended = () => {
        if (token !== epoch || !isOpen() || !playing) return;
        if (loop) {
          play();
          return;
        }
        if (tour && index + 1 < selected.length) {
          index++;
          show();
          play();
          return;
        }
        stop();
        label("Replay");
      };
      const part = soundPart();
      // A pointer or shortcut stroke can start on frame zero. Give a cold
      // decoder a short, bounded head start. Never queue a retrospective cue.
      const ready = sound.prime(part);
      if (part === "charge") sound.prime("ink");
      player.src = Wisp.url(path("webm"));
      if (ready && part === "cues") {
        await Promise.race([ ready, new Promise(resolve => setTimeout(resolve, 200)) ]);
        if (token !== epoch || !isOpen() || !playing) return;
      }
      player.play().catch(e => {
        if (e.name !== "AbortError") failed();
      });
    }

    function show(key) {
      dropVideo();
      $("mediaError").hidden = true;
      const scenes = Wisp.catalog[theme()].scenes;
      if (key) {
        const scene = scenes.findIndex(item => item.key === key);
        if (scene >= 0) index = scene;
      }
      selected.forEach(({row, name}, i) => {
        name.textContent = scenes[i].name;
        row.setAttribute("aria-pressed", i === index);
      });
      $("number").textContent = (index + 1) + " / " + scenes.length;
      frame.dataset.scene = current().key;
      onScene(current().key);
      $("scene").textContent = current().name;
      $("note").textContent = current().caption + " · " + current().note;
      $("tryLive").hidden = !action().live;
      const poster = still.cloneNode(false);
      poster.removeAttribute("src");
      still.replaceWith(poster);
      still = poster;
      poster.alt = current().name + " in " + Wisp.catalog[theme()].title + " · native preview";
      poster.onerror = () => {
        if (still === poster && !playing) failure("Preview image unavailable. Try Play.");
      };
      poster.src = Wisp.url(path("webp"));
    }

    function choose(i) {
      stop();
      index = (i + selected.length) % selected.length;
      show();
    }

    $("previous").onclick = () => choose(index - 1);
    $("next").onclick = () => choose(index + 1);
    $("loop").onclick = () => {
      loop = !loop;
      tour = false;
      flags();
      if (loop && !playing) play();
    };
    $("tour").onclick = () => {
      if (tour) {
        stop();
        return;
      }
      loop = false;
      tour = true;
      flags();
      index = 0;
      show();
      play();
    };
    $("tryLive").onclick = () => jump(action().live);
    button.onclick = () => {
      if (playing) {
        label("Resume");
        film.pause();
        cancelAnimationFrame(tick);
        sound.stop();
        loop = tour = false;
        flags();
      } else if (paused) {
        const token = epoch;
        label("Pause");
        film.play().catch(e => {
          if (token === epoch && e.name !== "AbortError")
            failure("Replay unavailable. Choose another scene.");
        });
      } else
        play();
    };
    return {stop, show, unload, soundPart};
  };
})();
