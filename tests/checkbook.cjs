// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// All inputs are synthetic and confined to a disposable headless context.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const {pathToFileURL, fileURLToPath} = require("node:url");
const {chromium, firefox} = require(process.env.WISP_PLAYWRIGHT || "playwright");
const root = path.resolve(__dirname, "..");
const work = path.join(root, ".build", "checks");
const themes = [ "magic", "warlord", "glitch", "blossom", "kaleidoscope", "monsoon" ];
const entries = {
  source : "docs/index.html",
  portable : ".build/assets/Spellbook.html"
};
const output = {
  offline : true,
  checks : []
};
const pass = (group, detail = {}) => {
  output.checks.push({group, ...detail});
  console.log("PASS", group, JSON.stringify(detail));
};

function instrument() {
  // Count graph nodes and scheduled starts. No samples or text are collected.
  const a = {
    starts : [],
    totalStarts : 0,
    contexts : new Set(),
    alive : new Set(),
    bad : [],
    decoded : [],
    maxAlive : 0
  };
  window.audioCheck = a;
  const proto = AudioBufferSourceNode.prototype;
  const start = proto.start, disconnect = proto.disconnect;
  proto.start = function(...args) {
    a.contexts.add(this.context);
    const event = {
      theme : document.documentElement.dataset.style,
      offset : args[1],
      loop : this.loop,
      length : Math.round(this.buffer.duration),
      t : performance.now()
    };
    a.starts.push(event);
    a.totalStarts++;
    a.alive.add(this);
    a.maxAlive = Math.max(a.maxAlive, a.alive.size);
    this.addEventListener("ended", () => a.alive.delete(this));
    return start.apply(this, args);
  };
  proto.disconnect = function(...args) {
    a.alive.delete(this);
    return disconnect.apply(this, args);
  };
  const decode = BaseAudioContext.prototype.decodeAudioData;
  BaseAudioContext.prototype.decodeAudioData = async function(...args) {
    const b = await decode.apply(this, args);
    if (window.lateAudio) await new Promise(r => setTimeout(r, window.lateAudio));
    let peak = 0;
    for (let i = 0; i < b.numberOfChannels; i++) {
      const data = b.getChannelData(i);
      for (let j = 0; j < data.length; j += 25) peak = Math.max(peak, Math.abs(data[j]));
    }
    if (b.numberOfChannels !== 2 || peak < .0001 || !Number.isFinite(peak)) a.bad.push(peak);
    a.decoded.push(Math.round(b.duration));
    return b;
  };
}

function observe() {
  const test = window.test = {events: [], frames: [], marks: [], disk: [], errors: []};
  document.addEventListener("visibilitychange", () => test.events.push(document.visibilityState));
  window.addEventListener("blur", () => test.events.push("blur"));
  window.addEventListener("focus", () => test.events.push("focus"));
  window.addEventListener("error", e => test.errors.push(e.message || "error"));
  const record = what => () => {
    test.disk.push(what);
    throw Error("Unexpected storage");
  };
  for (const name of ["localStorage", "sessionStorage", "indexedDB", "caches"]) {
    Object.defineProperty(window, name, {configurable : true, get : record(name)});
  }
  window.fetch = record("fetch");
  navigator.sendBeacon = record("beacon");
  window.XMLHttpRequest = record("XMLHttpRequest");
  window.WebSocket = record("WebSocket");
  // Geometry and timing, never the textarea's content.
  window.addEventListener("DOMContentLoaded", () => {
    if (!window.Wisp) return;
    const letter = Wisp.ink.letter, draw = Wisp.rim.draw;
    Wisp.ink.letter = (c, id, p, ...rest) => {
      if (test.marks.length < 400) test.marks.push([ id, p.back, p.x, p.y, p.born ]);
      return letter(c, id, p, ...rest);
    };
    Wisp.rim.draw = (c, w, h, id, state, ...rest) => {
      if (test.frames.length < 1300) test.frames.push({id, ...state});
      return draw(c, w, h, id, state, ...rest);
    };
  });
  window.paint = id => {
    const el = document.getElementById(id);
    const pixels = el.getContext("2d").getImageData(0, 0, el.width, el.height).data;
    for (let i = 3; i < pixels.length; i += 4)
      if (pixels[i]) return true;
    return false;
  };
}

async function open(browser, kind, options = {}) {
  const ctx = await browser.newContext({
    offline : true,
    serviceWorkers : "block",
    colorScheme : "dark",
    reducedMotion : "no-preference",
    viewport : {width : 1280, height : 814},
    ...options
  });
  ctx.setDefaultTimeout(5200);
  await ctx.addInitScript(instrument);
  await ctx.addInitScript(observe);
  const p = await ctx.newPage();
  const url = pathToFileURL(path.resolve(root, entries[kind]));
  const problems = [], traffic = [];
  p.on("pageerror", e => problems.push(e.message.slice(0, 220)));
  p.on("console", m => {
    if (m.type() === "error") problems.push(m.text().slice(0, 220));
  });
  p.on("request", request => {
    const value = request.url();
    if (/^(data|blob):/.test(value)) return;
    if (!value.startsWith("file:")) {
      problems.push("External request");
      return;
    }
    const name = path.relative(path.dirname(fileURLToPath(url)), fileURLToPath(value));
    traffic.push(name);
    if (name.startsWith("..")) problems.push("Read outside web directory");
  });
  p.on("requestfailed", r => {
    if (!/ABORTED|NS_BINDING_ABORTED|CANCELLED/.test(r.failure()?.errorText || ""))
      problems.push("Request failed " + String(r.failure()?.errorText));
  });
  await p.goto(url.href);
  await p.waitForFunction(() => !!window.Wisp?.sound);
  assert.equal(await p.evaluate(() => navigator.onLine), false);
  const click = s => p.locator(s).click();
  const press = k => p.keyboard.press(k);
  const choose = theme => click("#themes [data-theme=" + theme + "]");
  const mode = id => click("nav [data-page=" + id + "]");
  const ready = async () => p.waitForFunction(
      () => document.getElementById("film").currentTime > 0 && !document.getElementById("film").hidden);
  async function finish() {
    const actual = await p.evaluate(
        () => [test.errors, test.disk, audioCheck.bad, document.querySelector("#notice").textContent]);
    const storage = await ctx.storageState();
    if (kind === "portable")
      assert(traffic.every(s => s === "Spellbook.html"), "Portable read a companion file");
    await ctx.close();
    assert.deepEqual(actual, [ [], [], [], "" ]);
    assert.deepEqual(problems, []);
    assert.deepEqual(storage, {cookies : [], origins : []});
  }
  return {ctx, p, click, press, choose, mode, finish, ready, traffic, problems};
}

async function links(browser, kind) {
  const {p, choose, click, mode, finish, traffic} = await open(browser, kind);
  const entry = p.url();
  const card = p.locator('meta[property="og:image"]');
  if (kind === "source") {
    const project = "https://github.com/Matt-D333/wisp-effects";
    const links = await p.locator("header .project-links a").evaluateAll(items =>
      items.map(a => [a.id, a.href, a.target, a.rel]));
    const asset = links.find(([id]) => id === "windows")?.[1];
    assert(asset?.startsWith(project + "/releases/download/"));
    assert.match(asset.slice(project.length), /^\/releases\/download\/v(\d+\.\d+\.\d+)\/Wisp-\1-win-x64\.zip$/);
    assert.deepEqual(links, [["github", project, "_blank", "noopener noreferrer"],
                             ["windows", asset, "_blank", "noopener noreferrer"]]);
    const url = new URL(await card.getAttribute("content"));
    assert.equal(url.href, "https://matt-d333.github.io/wisp-effects/showcase/Wisp-card.jpg");
    assert(fs.existsSync(path.join(root, "docs/showcase/Wisp-card.jpg")));
    assert(!traffic.includes("showcase/Wisp-card.jpg"), "The writing screen loaded a link preview");
    const announcement = p.locator(".spotlight");
    assert(await announcement.isVisible());
    assert.equal(await announcement.locator("strong").textContent(), "Blossom & Monsoon");
    assert.equal(await announcement.locator("a, button").count(), 0);
    assert.equal(await p.locator("#themes button").count(), themes.length);
  } else {
    assert(await p.locator(".spotlight").isHidden());
    assert(!traffic.some(name => name.endsWith("-valley.webp")));
    assert.equal(await card.count(), 0);
  }
  const historySize = await p.evaluate(() => history.length);
  const address = async view => {
    assert.equal(p.url(), entry + "#" + view);
    assert.equal(await p.evaluate(() => history.length), historySize);
  };
  await p.locator("#writing").fill("Sample line");
  await choose("blossom");
  await address("write/blossom");
  await mode("charge");
  await address("charge/blossom");
  assert(await p.locator(".spotlight").isHidden());
  await mode("book");
  await address("book/blossom/letters");
  await click("#tryLive");
  await address("write/blossom");
  await mode("book");
  await click("#scenes [data-key=starfall]");
  await click("#tryLive");
  await address("charge/blossom");
  assert.equal(await p.inputValue("#writing"), "Sample line");
  await mode("book");
  await click("#scenes [data-key=seal]");
  assert(await p.locator("#tryLive").isHidden());
  await address("book/blossom/seal");
  await choose("kaleidoscope");
  await address("book/kaleidoscope/seal");
  await click("#next");
  await address("book/kaleidoscope/rift");
  await click("#previous");
  await click("#sound");
  await p.locator("#skip").focus();
  await p.keyboard.press("Enter");
  assert.equal(await p.evaluate(() => document.activeElement.id), "play");
  await address("book/kaleidoscope/seal");
  await p.reload();
  await p.waitForFunction(() => document.getElementById("frame")?.dataset.scene === "seal");
  assert.equal(await p.locator("html").getAttribute("data-style"), "kaleidoscope");
  assert.equal(await p.locator("#sound").getAttribute("aria-pressed"), "false");
  assert(await p.locator("#film").evaluate(v => v.paused));
  assert.equal(await p.locator("#writing").inputValue(), "");
  await mode("write");
  await address("write/kaleidoscope");
  await p.goto(entry + "#book/kaleidoscope/seal");
  await p.waitForFunction(() => document.documentElement.dataset.page === "book");
  await p.evaluate(() => {
    const replace = history.replaceState.bind(history);
    test.redirects = [];
    history.replaceState = (state, title, url) => {
      test.redirects.push(url);
      replace(state, title, url);
    };
  });
  await p.goto(entry + "#write/magic");
  await p.waitForSelector("#writing:visible");
  assert.equal(await p.locator("html").getAttribute("data-style"), "magic");
  await p.goto(entry + "#book/blossom/seal");
  await p.waitForFunction(() => document.getElementById("frame")?.dataset.scene === "seal" &&
                                document.documentElement.dataset.style === "blossom");
  assert.deepEqual(await p.evaluate(() => test.redirects), [], "A shared link exposed an intermediate view");
  await p.evaluate(() => {
    history.replaceState = () => { throw new DOMException("Unavailable", "SecurityError"); };
  });
  await choose("glitch");
  await mode("write");
  await p.locator("#writing").fill("Still works");
  assert.equal(await p.locator("#writing").inputValue(), "Still works");
  await finish();
  pass(kind + " · links follow the scene and exclude text and sound settings");
}

// Measure composited output, including the SVG filter. The underlying source
// image and video frames stay intact. Only the synthetic art layer is sampled.
async function temperature(page, layer) {
  const png = await page.locator(layer).screenshot();
  return page.evaluate(async data => {
    const image = new Image();
    image.src = "data:image/png;base64," + data;
    await image.decode();
    const canvas = document.createElement("canvas");
    canvas.width = image.width;
    canvas.height = image.height;
    const g = canvas.getContext("2d");
    g.drawImage(image, 0, 0);
    const pixels = g.getImageData(0, 0, image.width, image.height).data;
    let warm = 0, cool = 0;
    for (let i = 0; i < pixels.length; i += 4) {
      const delta = pixels[i] - pixels[i + 2];
      if (delta > 40) warm++;
      if (delta < -40) cool++;
    }
    return {warm, cool};
  }, png.toString("base64"));
}

async function colours(browser, kind) {
  const {p, click, press, choose, mode, finish, ready} = await open(browser, kind);
  const entry = p.url(), link = "?colours=226-178-100";
  const hash = () => new URL(p.url()).hash;
  const mix = () => p.locator("#channels input").evaluateAll(items => items.map(i => i.valueAsNumber));
  const pick = name => click("#swatches button:text-is('" + name + "')");
  const filtered = id => p.locator("#" + id).evaluate(el => getComputedStyle(el).filter !== "none");
  assert(await p.locator("#live .colours").isVisible());
  await choose("warlord");
  assert(!await filtered("ink"));
  await p.locator("#writing").fill("A made-up sample");
  const quick = name => "#liveSwatches [aria-label=" + name + "]";
  await p.locator("#writing").evaluate(el => el.setSelectionRange(2, 6));
  await click(quick("Glacier"));
  assert(await filtered("land") && await filtered("ink") && !await filtered("writing"));
  assert.equal(hash(), "#write/warlord");
  assert.deepEqual(await p.locator("#writing").evaluate(el =>
    [el.value, el.selectionStart, el.selectionEnd, document.activeElement === el]),
    ["A made-up sample", 2, 6, true]);
  await p.locator(quick("Glacier")).focus();
  await press("ArrowLeft");
  assert(!await filtered("ink"));
  assert.equal(await p.getAttribute(quick("Original"), "aria-pressed"), "true");
  assert.equal(await p.locator("#liveSwatches [tabindex='0']").count(), 1);
  await click("#live .colours");
  assert.deepEqual(await mix(), [0, 60, 100]);
  await click("#colourMotion");
  const before = await temperature(p, "#paletteArt");
  assert(before.warm > 400 && before.warm > before.cool);
  await pick("Glacier");
  const after = await temperature(p, "#paletteArt");
  assert(after.cool > 400 && after.cool > after.warm);
  for (const [name, expected] of Object.entries({
    Original : [0, 60, 100], Glacier : [226, 178, 100], Orchid : [257, 316, 100],
    Aurora : [158, 78, 96], Rose : [334, 15, 90], Ash : [0, 60, 0]
  })) {
    await pick(name);
    assert.deepEqual(await mix(), expected);
  }
  await p.locator("#baseHue").focus();
  await press("ArrowRight");
  assert.deepEqual(await mix(), [1, 60, 0]);
  assert.equal(await p.textContent("#colourName"), "Your mix");
  await click("#keepMix");
  await press("Escape");
  assert.equal(hash(), "#write/warlord");
  assert(!await filtered("ink"));
  await click("#live .colours");
  assert(!await p.isChecked("#keepMix"));
  assert.deepEqual(await mix(), [0, 60, 100]);
  await pick("Glacier");
  await click("#applyColours");
  assert.equal(hash(), "#write/warlord");
  assert(await filtered("ink") && !await filtered("writing"));
  await click("#live .colours");
  await click("#keepMix");
  await click("#applyColours");
  assert.equal(hash(), "#write/warlord" + link);
  await mode("charge");
  assert(await filtered("rim"));
  await click("#gather");
  await p.waitForFunction(() => paint("rim"));
  const charge = await temperature(p, "#rim");
  assert(charge.cool > charge.warm && charge.cool > 400);
  await click(quick("Original"));
  assert.equal(hash(), "#charge/warlord?colours=0-60-100");
  assert(await p.isEnabled("#cast") && !await filtered("rim"));
  await click(quick("Glacier"));
  await choose("magic");
  assert.equal(hash(), "#charge/magic");
  assert(!await filtered("ink") && !await filtered("rim"));
  await choose("warlord");
  assert.equal(hash(), "#charge/warlord" + link);
  assert.equal(await p.inputValue("#writing"), "A made-up sample");
  await mode("book");
  const keys = await p.evaluate(() => Wisp.catalog.warlord.scenes.map(scene => scene.key));
  for (const key of keys) {
    await click("#scenes [data-key=" + key + "]");
    await p.locator("#still").evaluate(el => el.decode());
    assert.equal(hash(), "#book/warlord/" + key + link);
    assert(await filtered("frame"));
    const scene = await temperature(p, "#frame");
    assert(scene.cool > 0 && scene.cool > scene.warm, key + " " + JSON.stringify(scene));
  }
  await click("#scenes [data-key=starfall]");
  await click("#play");
  await ready();
  assert(await filtered("frame"));
  await click("#bookSwatches [aria-label=Orchid]");
  assert.equal(hash(), "#book/warlord/starfall?colours=257-316-100");
  await click("#bookSwatches [aria-label=Glacier]");
  await click("#book .colours");
  await pick("Original");
  await click("#dismissColours");
  assert.equal(hash(), "#book/warlord/starfall" + link);
  await click("#sound");
  await p.reload();
  await p.waitForFunction(() => document.getElementById("frame").dataset.scene === "starfall");
  assert(await filtered("frame"));
  assert.equal(await p.inputValue("#writing"), "");
  assert.equal(await p.getAttribute("#sound", "aria-pressed"), "false");
  await click("#book .colours");
  assert.deepEqual(await mix(), [226, 178, 100]);
  assert(await p.isChecked("#keepMix"));
  await click("#keepMix");
  await click("#applyColours");
  assert.equal(hash(), "#book/warlord/starfall");
  for (const invalid of ["0-360-100", "360-0-90", "11-20-101", "0--1-99", "1-2-3&other", "junk"]) {
    await p.goto(entry + "#write/warlord?colours=" + invalid);
    await p.waitForFunction(() => document.documentElement.dataset.page === "write" &&
      !document.getElementById("ink").style.filter);
    assert(!await filtered("ink"));
  }
  await p.emulateMedia({reducedMotion:"reduce"});
  await click("#live .colours");
  await p.locator("#colourMotion").waitFor({state:"hidden"});
  for (const [width, height] of [[300, 566], [390, 762], [750, 460], [1140, 740]]) {
    await p.setViewportSize({width, height});
    const [spill, heightGap] = await p.locator("#colours").evaluate(d =>
      [d.scrollWidth - d.clientWidth, d.scrollHeight - d.clientHeight]);
    assert(spill < 2 && (height < 500 || heightGap < 2), [width, spill, heightGap].join(" / "));
  }
  await click("#dismissColours");
  await finish();
  pass(kind + " · colour preview, reset, optional bookmarks, playback and gallery", {scenes:keys.length});
}

async function palettes(browser, kind) {
  const {p, click, choose, press, finish} = await open(browser, kind);
  const name = p.locator("#paletteName"), saved = p.locator("#myPalettes");
  const openShelf = async () => {
    await click("#live .colours");
    await click("#paletteShelf summary");
  };
  const current = () => p.locator("#channels input").evaluateAll(items => items.map(i => i.valueAsNumber));
  const recipe = n => p.locator("#swatches button").nth(n).click();
  const apply = () => click("#applyColours");
  const hash = () => new URL(p.url()).hash;
  const trial = "Night & Day 🌙";
  await p.locator("#writing").fill("Fictional practice text");
  for (const theme of themes) {
    await choose(theme);
    await openShelf();
    const entry = await p.evaluate(id => Wisp.catalog[id], theme), palette = entry.palette;
    assert.equal(await p.textContent("#colourTitle"), entry.title + " colours");
    assert.deepEqual(await p.locator("#channels span").allTextContents(), palette.labels);
    assert.deepEqual(await current(), palette.choices[0].slice(1));
    assert(await saved.isDisabled());
    for (let n = 5; n >= 1; n--) {
      await recipe(n);
      assert.deepEqual(await current(), palette.choices[n].slice(1));
      assert.equal(await p.textContent("#colourName"), palette.choices[n][0]);
    }
    await click("#addPalette");
    assert(await p.isDisabled("#applyColours"));
    for (const bad of [" ", "mix=2", "a\u202eb"]) {
      await name.fill(bad);
      assert(await p.isDisabled("#confirmPalette"));
    }
    await name.fill(trial);
    await press("Enter");
    assert(await p.isEnabled("#applyColours"));
    await recipe(0);
    await click("#addPalette");
    await name.fill(trial.toLowerCase());
    assert(await p.isDisabled("#confirmPalette"));
    await press("Escape");
    assert(await p.isVisible("#colours"));
    await saved.selectOption({label:trial});
    assert.deepEqual(await current(), palette.choices[1].slice(1));
    await click("#keepMix");
    await apply();
    assert.equal(hash(), "#write/" + theme + "?colours=" + palette.choices[1].slice(1).join("-"));
    assert.equal(await p.inputValue("#writing"), "Fictional practice text");
    assert(!await p.locator("#writing").evaluate(n => n.style.filter));
    await openShelf();
    assert.equal(await p.textContent("#colourName"), trial);
    await click("#renamePalette");
    await name.fill("Another <mix>");
    await click("#confirmPalette");
    await click("#dismissColours");
    await openShelf();
    assert.equal(await p.textContent("#colourName"), trial, "cancel must discard rename");
    await click("#renamePalette");
    await name.fill("Starlight");
    await press("Enter");
    await apply();
  }
  assert(await p.locator("#themes img").evaluateAll(cards => cards.every(c => c.style.filter)));
  for (const theme of themes) {
    await choose(theme);
    await openShelf();
    assert.equal(await p.textContent("#colourName"), "Starlight");
    await click("#removePalette");
    await click("#cancelPalette");
    assert(!await saved.isDisabled());
    await click("#removePalette");
    await click("#confirmPalette");
    assert(await saved.isDisabled());
    await click(theme === themes[0] ? "#dismissColours" : "#applyColours");
  }
  await choose(themes[0]);
  const link = hash(), choice = link.split("=")[1].split("-").map(Number);
  await p.reload();
  await p.waitForFunction(() => !!window.Wisp?.sound);
  await openShelf();
  assert.deepEqual(await current(), choice);
  assert(await saved.isDisabled(), "bookmark restored a private name");
  assert.equal(await p.inputValue("#writing"), "");
  await click("#dismissColours");
  await choose("kaleidoscope");
  for (const [width,height] of [[300,566],[390,762],[910,518]]) {
    await p.setViewportSize({width,height});
    await openShelf();
    await click("#addPalette");
    const room = await p.locator("#colours").evaluate(d => d.scrollWidth - d.clientWidth);
    assert(room <= 1, width + "px palette name prompt overflow");
    await name.fill("Sunset");
    await press("Enter");
    assert.equal(await p.textContent("#colourName"), "Sunset");
    await click("#dismissColours");
  }
  await finish();
  pass(kind + " · separate named palettes, duplicate checks, cancellation, mobile and numeric-only bookmarks",
       {themes:themes.length});
}

async function navigation(browser, kind) {
  const {p, press, choose, mode, finish, traffic} = await open(browser, kind);
  const field = p.locator("#writing");
  const reset = async text => {
    await field.fill(text);
    await press("Escape");
    await p.evaluate(() => { test.moves = []; });
  };
  await p.evaluate(() => {
    const proto = Wisp.Navigation.prototype;
    for (const method of ["travel", "turn", "select"]) {
      const draw = proto[method];
      proto[method] = function(...args) {
        draw.apply(this, args);
        if (method === "select") {
          if (this.selected) test.moves.push({method, rows : this.selected.boxes.length});
        } else if (this.stroke) {
          const {span, x, y, to} = this.stroke;
          test.moves.push({method, span, x, y, to});
        }
      };
    }
    test.moves = [];
  });
  async function move(key, span) {
    await p.evaluate(() => { test.moves = []; });
    await press(key);
    await p.waitForFunction(span => test.moves.some(m => m.span === span) && paint("ink"), span);
    return p.evaluate(() => test.moves.find(m => m.span));
  }
  const quote = "quiet embers\nunder the ash";
  for (const theme of themes) {
    await choose(theme);
    await reset(quote);
    const left = await move("ArrowLeft", .23);
    assert(left.x > left.to.x && left.y === left.to.y);
    const home = await move("Home", .32);
    assert(home.x > home.to.x && home.to.y === left.to.y, "Home landed on another row");
    await move("Control+ArrowRight", .32);
    const up = await move("ArrowUp", .23);
    assert(up.y > up.to.y);
    await move("ArrowDown", .23);
    await move("End", .32);
    await move("Shift+ArrowLeft", .23);
    await p.waitForFunction(() => test.moves.some(m => m.rows === 1));
    assert.deepEqual(await field.evaluate(e => [e.selectionStart, e.selectionEnd]),
                     [quote.length - 1, quote.length]);
    assert.equal(await field.inputValue(), quote);
    await press("Escape");
    assert(!await p.evaluate(() => paint("ink")));
  }
  await choose("warlord");
  await mode("charge");
  await reset("abc\n\nz");
  await field.evaluate(el => el.setSelectionRange(3, 3));
  const blank = await move("ArrowRight", .23);
  assert(blank.to.y > blank.y, "First blank line skipped");
  const row = await move("ArrowRight", .23);
  assert(row.to.y > blank.to.y && row.to.x === blank.to.x, "Extra newline misplaced");
  await reset("abc\n");
  await field.evaluate(el => el.setSelectionRange(3, 3));
  const last = await move("ArrowRight", .23);
  assert.equal(last.to.y, blank.to.y, "Empty final line misplaced");
  await reset("Turn a page.\n".repeat(80));
  await field.evaluate(el => { el.scrollTop = el.scrollHeight; });
  await move("PageUp", .255);
  await move("PageDown", .255);
  await reset(quote);
  await move("Control+ArrowLeft", .32);
  await p.waitForFunction(() => !paint("ink"));
  await press("Control+a");
  await p.waitForFunction(() => test.moves.some(m => m.rows >= 2) && paint("ink"));
  await p.waitForTimeout(380);
  assert(await p.evaluate(() => paint("ink")), "Selection faded with caret");
  await p.locator("#stage").screenshot({path : path.join(work, kind + "-selection.png")});
  await press("ArrowLeft");
  await p.waitForFunction(() => !paint("ink"));
  assert.deepEqual(await p.evaluate(() => [document.getElementById("meter").getAttribute("aria-valuenow"),
    paint("rim"), document.getElementById("mirror").textContent, audioCheck.starts.length]), ["0", false, "", 0]);
  await press("ArrowLeft");
  await p.waitForTimeout(75);
  assert(!await p.evaluate(() => paint("ink")), "A stationary key painted a trail");
  await move("ArrowRight", .23);
  await choose("magic");
  assert(!await p.evaluate(() => paint("ink")));
  await p.emulateMedia({reducedMotion : "reduce"});
  await p.waitForFunction(() => document.documentElement.classList.contains("quiet"));
  await press("ArrowRight");
  await press("Control+a");
  await p.waitForTimeout(90);
  assert(!await p.evaluate(() => paint("ink")));
  assert(!traffic.some(s => s.includes("media/")));
  await finish();
  pass(kind + " · silent caret, word, line, page, Shift, selection, suppression and theme change");
}

async function writing(browser, kind) {
  const {p, click, press, choose, mode, finish, traffic} = await open(browser, kind);
  const editor = p.locator("#writing");
  assert.equal(await editor.inputValue(), "");
  assert.equal(await p.evaluate(() => document.activeElement.id), "writing");
  assert.equal(await p.getAttribute("#sound", "aria-pressed"), "false");
  assert.equal(await p.locator("#gain").inputValue(), "35");
  assert.equal(await p.getAttribute("[data-mix=mist]", "aria-pressed"), "true");
  assert(!await p.isChecked("#pointerAudio") && !await p.isChecked("#shortcutAudio"));
  assert.match(await p.textContent(".credit"), /@Matt-D333/);
  for (const link of ["#windows", "#github", "#support"])
    assert.equal(await p.locator(link).count(), kind === "portable" ? 0 : 1);
  assert(!traffic.some(x => x.includes("media/")));
  assert.equal(await p.evaluate(() => audioCheck.decoded.length), 0);
  await p.keyboard.type("A plain paragraph and a correction");
  await press("Enter");
  await press("Shift+Enter");
  await press("Backspace");
  assert.equal(await editor.inputValue(), "A plain paragraph and a correction\n");
  await p.waitForFunction(() => test.marks.some(([ _, back ]) => !back));
  assert.deepEqual(
      await p.evaluate(
          () =>
              [test.frames.length, paint("rim"), document.querySelector("#mirror").textContent,
               document.querySelector("#meter").getAttribute("aria-valuenow"), audioCheck.starts.length]),
      [ 0, false, "", "0", 0 ]);
  await press("Escape");
  await editor.evaluate(el => el.setSelectionRange(2, 7));
  for (const id of themes) {
    await choose(id);
    assert.deepEqual(
        await editor.evaluate(el => [el.selectionStart, el.selectionEnd, document.activeElement === el]),
        [ 2, 7, true ]);
    await p.waitForFunction(id => {
      const land = document.querySelector("#land");
      return land.dataset.owner === id && land.naturalWidth > 0 && !land.hidden;
    }, id);
  }
  await p.keyboard.type("short");
  assert.equal(await editor.inputValue(), "A short paragraph and a correction\n");
  await press("Escape");
  for (const id of themes) {
    await choose(id);
    await p.evaluate(() => {test.marks.length = 0});
    await press("x");
    await p.waitForFunction(id => test.marks.some(x => x[0] === id && !x[1]) && paint("ink"), id);
    await press("Backspace");
    await p.waitForFunction(id => test.marks.some(x => x[0] === id && x[1]) && paint("ink"), id);
    const delta = await p.evaluate(() => {
      const a = test.marks.find(x => !x[1]), b = test.marks.find(x => x[1]);
      return Math.hypot(a[2] - b[2], a[3] - b[3]);
    });
    assert(delta < 1.01, "Creation/deletion alignment: " + id);
    await p.evaluate(() => {test.marks.length = 0});
    await press("x");
    await press("ArrowLeft");
    await press("Delete");
    await p.waitForFunction(id => test.marks.some(x => x[0] === id && x[1]), id);
    const forward = await p.evaluate(() => {
      const a = test.marks.find(x => !x[1]), b = test.marks.find(x => x[1]);
      return Math.hypot(a[2] - b[2], a[3] - b[3]);
    });
    assert(forward < 1.01, "Forward deletion alignment: " + id);
    await press("Escape");
    assert.deepEqual(await p.evaluate(() => [paint("ink"), paint("rim")]), [ false, false ]);
  }
  const value = await editor.inputValue();
  await p.evaluate(() => {
    const buttons = [...document.querySelectorAll("#themes button") ];
    for (let i = 0; i < 80; i++) buttons[(i * 3) % buttons.length].click();
    buttons[2].click();
  });
  await p.waitForFunction(() => document.querySelector("#land").dataset.owner === "glitch");
  assert.equal(await editor.inputValue(), value);
  assert(!traffic.some(x => x.includes("media/")));
  await click("#clear");
  await p.keyboard.insertText("🌠 A tiny lantern. ".repeat(176));
  // Playwright's long insertText in Firefox moves the insertion point but
  // can leave the first row visible. Put the viewport at the end explicitly.
  await press("Control+End");
  await p.waitForFunction(() => document.querySelector("#writing").scrollTop > 80);
  const old = await editor.evaluate(el => el.scrollTop);
  await choose("blossom");
  assert(Math.abs(await editor.evaluate(el => el.scrollTop) - old) < 2, "Switch changed scroll position");
  await press("Backspace");
  await p.waitForFunction(() => paint("ink"));
  await click("#clear");
  await editor.focus();
  await press("Enter");
  await p.keyboard.insertText("A");
  await p.waitForFunction(() => paint("ink"));
  await p.waitForTimeout(380);
  assert(!await p.evaluate(() => paint("ink")));
  assert.equal(await editor.inputValue(), "\nA");
  await mode("book");
  assert(traffic.every(x => !x.endsWith(".webm") && !/^play\/media\/.*js/.test(x)));
  await mode("write");
  assert.equal(await editor.inputValue(), "\nA");
  for (const [view, width, sample] of [
         ["write", 390, "Repeated colours travel between the edges. ".repeat(40) + "🌀"],
         ["charge", 411, "Tide and ash. ".repeat(9) + "aaaaaW"]
       ]) {
    await p.setViewportSize({width, height : 810});
    await mode(view);
    await editor.fill("");
    await p.keyboard.insertText(sample);
    const error = await editor.evaluate(el => {
      const mirror = document.querySelector("#mirror");
      const scrollbar = el.offsetWidth - el.clientWidth;
      return Math.abs(el.getBoundingClientRect().width - scrollbar - mirror.getBoundingClientRect().width);
    });
    assert(error < .02, "Glints must wrap at the editor’s fractional width in " + view);
  }
  await p.reload();
  assert.equal(await editor.inputValue(), "");
  assert.equal(await p.getAttribute("#sound", "aria-pressed"), "false");
  await finish();
  pass(kind + " · ordinary typing, selection, scroll, reset, 80 rapid changes, no media preload");
}

async function charge(browser, kind) {
  const {p, mode, press, choose, click, finish} = await open(browser, kind);
  const editor = p.locator("#writing");
  await mode("charge");
  for (const id of themes) {
    await choose(id);
    await editor.focus();
    await p.evaluate(() => {
      test.frames.length = 0;
    });
    await p.keyboard.type("A new dawn");
    await p.waitForFunction(() => test.frames.at(-1)?.q === 1 && paint("rim"));
    await press("Backspace");
    assert.equal(await p.getAttribute("#meter", "aria-valuenow"), "100");
    await press("Shift+Enter");
    const text = await editor.inputValue();
    assert(text.endsWith("\n"));
    await press("Enter");
    assert.equal(await editor.inputValue(), text);
    await p.waitForFunction(() => test.frames.some(x => x.u > 0));
    const edge = await p.evaluate(() => {
      const j = test.frames.findIndex(x => x.u > 0);
      return [ test.frames[j - 1], test.frames[j] ];
    });
    for (const key of ["id", "q", "beat", "phase"])
      assert.equal(edge[0][key], edge[1][key], "Changed edge " + id + "/" + key);
    assert.equal(edge[1].id, id);
    await p.waitForFunction(() => !paint("rim") && !paint("ink"));
    await click("#gather");
    await p.waitForFunction(() => paint("rim"));
    await press("Enter");
    await p.waitForTimeout(90);
    await choose(themes[(themes.indexOf(id) + 1) % themes.length]);
    assert.deepEqual(
        await p.evaluate(
            () =>
                [paint("rim"), paint("ink"),
                 document.querySelector("#meter").getAttribute("aria-valuenow")]),
        [ false, false, "0" ]);
  }
  await click("#clear");
  await click("#gather");
  const result = await editor.evaluate(el => {
    // Some IMEs issue a final input event after compositionend and some do not.
    const init = {cancelable: true, bubbles: true};
    el.dispatchEvent(new CompositionEvent("compositionstart", init));
    el.dispatchEvent(new KeyboardEvent("keydown", {...init, key: "Enter", isComposing: true}));
    const line = new InputEvent("beforeinput", {...init, inputType: "insertLineBreak"});
    el.dispatchEvent(line);
    const key = new KeyboardEvent("keydown", {...init, key: "Enter"});
    el.dispatchEvent(key);
    el.dispatchEvent(new CompositionEvent("compositionend", {...init, data: ""}));
    return [line.defaultPrevented, key.defaultPrevented, document.getElementById("cast").disabled];
  });
  assert.deepEqual(result, [false, false, false], "Composition Enter should confirm input");
  await press("Escape");
  for (const finalEvent of [null, "insertText", "insertFromComposition", ""]) {
    await editor.evaluate((el, finalEvent) => {
      test.marks.length = 0;
      const data = "梅";
      el.dispatchEvent(new CompositionEvent("compositionstart"));
      el.setRangeText(data, el.value.length, el.value.length, "end");
      el.dispatchEvent(new InputEvent("input", {data, inputType:"insertCompositionText", isComposing:true}));
      el.dispatchEvent(new CompositionEvent("compositionend",{data}));
      if (finalEvent !== null) el.dispatchEvent(new InputEvent("input", {data, inputType: finalEvent}));
    }, finalEvent);
    await p.waitForFunction(() => test.marks.length > 0);
    const level = +await p.getAttribute("#meter", "aria-valuenow");
    assert(level > 0 && level < 14, "Single confirmed composition should contribute one pulse");
    await press("Escape");
  }
  await click("#clear");
  await p.keyboard.type("A");
  await p.waitForFunction(() => paint("rim"));
  const val = Number(await p.getAttribute("#meter", "aria-valuenow"));
  assert(val > 0 && val < 20);
  await press("Backspace");
  await p.waitForTimeout(65);
  assert(Number(await p.getAttribute("#meter", "aria-valuenow")) <= val, "Delete added charge");
  await p.waitForFunction(
      () => !paint("rim") && document.querySelector("#meter").getAttribute("aria-valuenow") === "0");
  await click("#tune");
  await click("#quick");
  await click("#settings .end .close");
  await editor.focus();
  await p.keyboard.type("starligh");
  assert(await p.locator("#cast").isDisabled());
  await p.keyboard.type("t");
  await p.waitForFunction(() => !document.getElementById("cast").disabled);
  assert(Number(await p.getAttribute("#meter", "aria-valuenow")) < 50, "Desktop pace unexpectedly quick");
  const mobileEnter = await editor.evaluate(el => {
    const e = new InputEvent("beforeinput", {inputType : "insertLineBreak", cancelable : true});
    el.dispatchEvent(e);
    return e.defaultPrevented;
  });
  assert(mobileEnter);
  await press("Escape");
  await mode("write");
  await editor.focus();
  const plain = await editor.evaluate(el => {
    const e = new InputEvent("beforeinput", {inputType : "insertLineBreak", cancelable : true});
    el.dispatchEvent(e);
    return e.defaultPrevented;
  });
  assert(!plain);
  await finish();
  pass(
      kind +
      " · six matched releases, charge decay, quick and native pacing, IME and mobile event simulations");
}


async function audio(browser, kind) {
  const {p, click, mode, press, choose, finish} = await open(browser, kind);
  const audible = () => p.evaluate(() => audioCheck.alive.size);
  const silence = () => p.waitForFunction(
      () =>
          audioCheck.alive.size === 0 && [...audioCheck.contexts ].every(ctx => ctx.state === "suspended"));
  await p.evaluate(() => window.lateAudio = 280);
  await click("#sound");
  await mode("charge");
  await click("#gather");
  await choose("warlord");
  await click("#sound");
  await p.waitForTimeout(550);
  assert.equal(await audible(), 0, "Old audio revived after mute");
  await p.evaluate(() => window.lateAudio = 0);
  await mode("write");
  await click("#sound");
  await p.waitForFunction(() => audioCheck.decoded.length >= 3);
  for (const id of themes) {
    await choose(id);
    await p.locator("#writing").focus();
    await p.evaluate(() => {
      audioCheck.starts.length = 0;
    });
    await p.waitForTimeout(90);
    await p.keyboard.type("Ok", {delay : 150});
    await press("Backspace");
    await p.waitForFunction(() => audioCheck.starts.some(a => a.offset >= 1.25 && !a.loop));
    const recorded = await p.evaluate(() => audioCheck.starts);
    assert(recorded.some(a => a.length === 2 && a.offset < 1.25));
    assert(recorded.every(a => a.theme === id));
    await mode("charge");
    await click("#gather");
    await p.waitForFunction(() => audioCheck.starts.filter(a => a.loop).length >= 3);
    await press("Enter");
    await p.waitForFunction(() => audioCheck.starts.some(a => a.length === 16 && a.offset === 14));
    await press("Escape");
    await silence();
    await mode("write");
  }
  await click("#tune");
  await click("#pointerAudio");
  await click("#shortcutAudio");
  await click("#settings .end .close");
  await mode("book");
  await click("#scenes [data-key=starfall]");
  await p.evaluate(() => audioCheck.starts.length = 0);
  await click("#play");
  await p.waitForFunction(
      () => audioCheck.starts.some(a => a.length === 2 && !a.loop) &&
          audioCheck.starts.some(a => a.length === 16 && a.loop));
  await p.waitForFunction(() => audioCheck.starts.some(a => a.length === 16 && a.offset === 14 && !a.loop));
  await press("Escape");
  await silence();
  await click("#scenes [data-key=transfer]");
  await click("#play");
  await p.waitForFunction(() => audioCheck.starts.some(a => a.length === 6 && a.offset === 3));
  assert(await p.evaluate(() => audioCheck.starts.some(a => a.length === 6 && a.offset === 2.4)));
  await click("#sound");
  await silence();
  const n = await p.evaluate(() => audioCheck.starts.length);
  await p.waitForTimeout(180);
  assert.equal(await p.evaluate(() => audioCheck.starts.length), n);
  await press("Escape");
  await mode("write");
  await choose("magic");
  await click("#tune");
  await click("#listen");
  for (const mix of ["veil", "halo", "mist"]) {
    await click("[data-mix=" + mix + "]");
    await p.waitForTimeout(160);
  }
  await p.locator("#gain").focus();
  await press("Home");
  await click("#settings .end .close");
  await p.locator("#writing").focus();
  await p.keyboard.type("No audio");
  assert.equal(await p.evaluate(() => audioCheck.starts.length), n);
  await click("#tune");
  await p.locator("#gain").focus();
  await press("End");
  await click("#settings .end .close");
  await p.locator("#writing").focus();
  await p.keyboard.type("Yes");
  await p.waitForFunction(n => audioCheck.starts.length > n, n);
  await p.evaluate(() => {
    const b = document.getElementById("sound");
    for (let i = 0; i < 18; i++) b.click();
    if (b.getAttribute("aria-pressed") === "true") b.click();
  });
  await silence();
  await click("#tune");
  await click("[data-mix=halo]");
  await click("#listen");
  await click("#settings .end .close");
  await p.locator("#writing").focus();
  await p.waitForTimeout(160);
  await p.evaluate(() => {
    audioCheck.starts.length = 0;
  });
  await press("t");
  await p.waitForFunction(() => audioCheck.starts.length === 1);
  await silence();
  await p.waitForTimeout(320);
  await press("u");
  await p.waitForFunction(() => audioCheck.starts.length === 2);
  await press("Escape");
  await silence();
  const evidence = await p.evaluate(() => ({
                                      decodes : audioCheck.decoded.length,
                                      starts : audioCheck.totalStarts,
                                      peakVoices : audioCheck.maxAlive
                                    }));
  assert(evidence.peakVoices <= 14, "Voice limit");
  await finish();
  pass(kind + " · optional Web Audio, profiles, Enter layers, zero volume, mute, late loads", evidence);
}

async function controls(browser, kind) {
  const {p, press, finish} = await open(browser, kind, {reducedMotion : "reduce", colorScheme : "light"});
  const focus = s => p.locator(s).focus();
  const active = () => p.evaluate(() => document.activeElement.id);
  await p.keyboard.type("plain");
  await press("Backspace");
  assert(await p.evaluate(
      () => document.documentElement.classList.contains("light") &&
          document.documentElement.classList.contains("quiet") && test.marks.length === 0 &&
          !paint("ink")));
  await focus("[data-theme=magic]");
  await press("ArrowRight");
  await press("ArrowRight");
  assert.equal(await p.getAttribute("html", "data-style"), "glitch");
  await press("End");
  assert.equal(await p.getAttribute("html", "data-style"), themes.at(-1));
  await press("Home");
  await focus("#light");
  await press("Space");
  assert(!await p.evaluate(() => document.documentElement.classList.contains("light")));
  await focus("#tune");
  await press("Enter");
  await focus("[data-level='0']");
  await press("ArrowRight");
  assert.equal(await p.getAttribute("[data-level='1']", "aria-pressed"), "true");
  assert(await p.locator("#reduce").isDisabled());
  assert(await p.locator("#reduce + small").isVisible(), "Explain when the device controls motion");
  await press("Escape");
  assert(!await p.locator("#settings").isVisible());
  await focus("#guide");
  await press("Space");
  await press("Escape");
  await focus("nav [data-page=write]");
  await press("ArrowRight");
  assert.equal(await p.getAttribute("html", "data-page"), "charge");
  // The close event arrives after the browser has already restored focus.
  assert.equal(await p.evaluate(async () => {
    const opener = document.getElementById("guide"), about = document.getElementById("about");
    opener.focus();
    opener.click();
    const closed = new Promise(r => about.addEventListener("close", r, {once : true}));
    about.close();
    document.getElementById("gather").focus();
    await closed;
    return document.activeElement.id;
  }), "gather", "Closing the guide must not steal the next keystroke");
  await press("Enter");
  await p.waitForFunction(() => paint("rim"));
  assert.equal(await active(), "writing");
  assert(
      await p.evaluate(() => {
        const el = document.getElementById("rim");
        return !el.getContext("2d").getImageData(14, 14, el.width - 28, el.height - 28).data.some(Boolean);
      }),
      "Reduced motion should leave a static narrow rim");
  await press("Escape");
  assert.equal(await p.inputValue("#writing"), "plai");
  await focus("nav [data-page=book]");
  await press("Space");
  await focus("#scenes button:first-child");
  await press("ArrowDown");
  await press("End");
  assert.equal(await p.textContent("#number"), "13 / 13");
  assert(await p.evaluate(() => !document.querySelector("video").hasAttribute("src")));
  await focus("#play");
  await press("Space");
  await p.waitForFunction(() => !document.querySelector("video").paused);
  await press("Escape");
  assert(await p.evaluate(() => document.querySelector("video").paused));
  await focus("nav [data-page=write]");
  await press("Enter");
  await focus("#writing");
  await press("Tab");
  assert.equal(await active(), "discover");
  await press("Shift+Tab");
  assert.equal(await active(), "writing");
  await p.emulateMedia({reducedMotion : "no-preference"});
  await p.waitForFunction(() => !document.documentElement.classList.contains("quiet"));
  await p.keyboard.press("a");
  await p.waitForFunction(() => paint("ink"));
  await p.emulateMedia({reducedMotion : "reduce"});
  await p.waitForFunction(() => !paint("ink") && document.documentElement.classList.contains("quiet"));
  await finish();
  pass(kind + " · keyboard-only path, dialogs, light page, reduced motion and runtime change");
}

async function layout(browser, kind) {
  const {p, finish} = await open(browser, kind, {viewport : {width : 390, height : 844}, hasTouch : true});
  const widths = [
    300, 320, 344, 355, 356, 360, 375, 390, 414, 420, 455, 456, 480, 540, 541, 639,
    640, 641, 660, 661, 740, 790, 791, 820, 912, 1000, 1001, 1024, 1100, 1101, 1140, 1141, 1240, 1241, 1280, 1440, 1920
  ];
  for (const mode of ["write", "charge", "book"]) {
    await p.locator("nav [data-page=" + mode + "]").tap();
    for (const width of widths) {
      await p.setViewportSize({width, height : width <= 390 ? 640 : width > 1200 ? 844 : 740});
      const result = await p.evaluate(() => {
        const bad = [];
        for (const el of document.querySelectorAll(
                 "body,main,header,.top,nav,.spotlight,#themes,button:not([hidden]),.transport,#casting,#practice,footer,footer a,.play-bar,.project-bar,.project-links")) {
          if (el.clientWidth > 0 && el.scrollWidth > el.clientWidth + 2) bad.push(el.id || el.className || el.nodeName);
        }
        const links = document.querySelectorAll(".project-links a");
        const banner = document.querySelector(".spotlight");
        const writing = document.documentElement.dataset.page === "write";
        if (!!banner.offsetHeight !== (links.length > 0 && writing)) bad.push("banner visibility");
        if (banner.offsetHeight) {
          const title = banner.querySelector("strong");
          if (title.offsetHeight > parseFloat(getComputedStyle(title).lineHeight) + 1)
            bad.push("wrapped banner title");
        }
        if (links.length) {
          // Exercise the pinned links even far down the replay gallery.
          window.scrollTo(0, document.documentElement.scrollHeight);
          const label = document.querySelector("nav [data-page=charge] > span");
          if (label.getBoundingClientRect().height > 26) bad.push("wrapped mode label");
          if (document.querySelector("#sound span").getBoundingClientRect().height > 25)
            bad.push("wrapped sound label");
        }
        for (const link of links) {
          const b = link.getBoundingClientRect();
          if (b.width < 40 || b.height < 35 || b.left < 0 || b.right > innerWidth ||
              b.top < 0 || b.bottom > innerHeight ||
              document.elementFromPoint(b.x + b.width / 2, b.y + b.height / 2)?.closest("a") !== link)
            bad.push(link.id + " unreachable");
        }
        if (links.length) window.scrollTo(0, 0);
        const label = document.querySelector("section:not([hidden]) .colours span");
        if (!label?.offsetWidth || label.getBoundingClientRect().right > innerWidth)
          bad.push("missing Colours label");
        const field = document.getElementById("writing");
        if (field.clientWidth && (field.clientWidth < 200 || field.clientHeight < 100))
          bad.push("tiny field");
        for (const span of document.querySelectorAll("#themes span")) {
          const box = span.getBoundingClientRect(), card = span.parentNode.getBoundingClientRect();
          if (box.height > card.height - 4 || box.width > card.width * .70) bad.push("theme names");
        }
        return bad;
      });
      assert.deepEqual(result, [], mode + " overflows at " + width + "px: " + result.join(","));
    }
  }
  await p.locator("nav [data-page=charge]").tap();
  for (const [width, height] of [[320, 568], [375, 635], [390, 690]]) {
    await p.setViewportSize({width, height});
    await p.evaluate(() => scrollTo(0, 0));
    const box = await p.locator("#cast").boundingBox();
    assert(box.y + box.height <= height, "Release below fold at " + width + " x " + height +
        " (" + Math.ceil(box.y + box.height) + ")");
  }
  await p.locator("#gather").tap();
  assert(await p.locator("#clear").isEnabled(), "Empty charge needs a touch stop");
  await p.locator("#clear").tap();
  assert(await p.locator("#cast").isDisabled());
  assert(await p.locator("#clear").isDisabled());
  await p.locator("#writing").tap();
  await p.keyboard.insertText("Small stage");
  await p.setViewportSize({width : 390, height : 350});
  await p.waitForFunction(() => document.querySelector("#stage").style.getPropertyValue("--editor-room"));
  const fits = await p.evaluate(() => {
    const input = document.querySelector("#writing").getBoundingClientRect();
    const release = document.querySelector("#cast").getBoundingClientRect();
    const top = document.querySelector("header.online .project-bar")?.getBoundingClientRect().bottom || 0;
    return input.y >= top && input.height >= 100 && release.bottom <= innerHeight;
  });
  assert(fits, "The typing box and release must fit a simulated short viewport");
  assert.equal(await p.inputValue("#writing"), "Small stage");
  await p.setViewportSize({width : 320, height : 568});
  await p.waitForFunction(() => !document.querySelector("#stage").style.getPropertyValue("--editor-room"));
  await p.locator("#clear").tap();
  await p.locator("#tune").tap();
  assert(await p.locator("#settings").evaluate(el => el.scrollWidth <= el.clientWidth));
  assert(!await p.locator("#reduce + small").isVisible());
  await p.setViewportSize({width : 375, height : 700});
  assert(await p.locator("#settings").evaluate(el => el.scrollHeight <= el.clientHeight),
         "The Done button should fit on a phone without scrolling");
  await p.locator("#settings .option").first().tap();
  assert(await p.locator("#reduce").isChecked());
  await p.locator("#reduce").tap();
  assert(!await p.locator("#reduce").isChecked());
  await p.locator("#settings .end .close").tap();
  await p.locator("nav [data-page=write]").tap();
  await p.locator("[data-theme=warlord]").tap();
  await p.locator("#writing").tap();
  await p.keyboard.insertText("A touch");
  await p.waitForFunction(() => paint("ink"));
  await p.locator("[data-theme=blossom]").tap();
  assert.equal(await p.inputValue("#writing"), "A touch");
  await finish();
  pass(kind + " · touch and layout", {widths : widths.length, pages : 3});
}

async function edges(browser, kind) {
  const {p, finish} = await open(browser, kind);
  // Match ThemeFrames.FireTravel using the live brush and its own pixel scale.
  const motion = await p.evaluate(() => {
    const c = document.createElement("canvas").getContext("2d", {willReadFrequently:true});
    c.canvas.width = 448;
    c.canvas.height = 62;
    function fire(phase, q) {
      c.clearRect(0, 0, 448, 62);
      Wisp.rim.band(c, "warlord", 448, 62, 2, q, phase, .9, 0, false, 1);
      return c.getImageData(0, 8, 448, 54).data;
    }
    return [38.7, 185.3, 401.2].map(phase => {
      const start = fire(phase, 1), step = fire(phase + 1.64 / 60, 1);
      const dip = fire(phase + 1.64 / 60, .998);
      let moved = 0, drift = 0;
      for (let i = 3; i < step.length; i += 4) {
        moved += Math.abs(step[i] - start[i]);
        drift += Math.abs(step[i] - dip[i]);
      }
      return {phase, moved, drift};
    });
  });
  for (const {phase, moved, drift} of motion)
    assert(moved > 0 && drift * 4 < moved, "Fire jumped at " + phase + " (" + drift + " vs " + moved + ")");
  const mismatches = await p.evaluate(() => {
    const c = document.createElement("canvas").getContext("2d", {willReadFrequently : true});
    const w = 327, h = 365;
    c.canvas.width = Math.round(w * 1.6);
    c.canvas.height = Math.round(h * 1.6);
    c.scale(c.canvas.width / w, c.canvas.height / h);
    const read = () => c.getImageData(0, 0, c.canvas.width, c.canvas.height).data;
    const failures = [];
    for (const id of Object.keys(Wisp.catalog)) {
      const draw = (light, q, u, phase) => {
        c.clearRect(-4, -4, w + 8, h + 8);
        Wisp.rim.draw(c, w, h, id, {q, u, phase, beat : .9}, light, 1, false);
      };
      for (const u of [0, .06, .1, .18, .47, .88]) {
        // Resizing forces fresh edge buffers. A shrinking wave must match even
        // if a much larger wave occupied the same buffers one frame earlier.
        for (const side of [0, 1])
          Wisp.rim.band(c, id, 41, 21, side, 1, 4.1, .47, 0, false, 1);
        draw(false, 1, u, 4.23);
        const fresh = read();
        if (["magic", "blossom", "monsoon"].includes(id) && u === 0) {
          // Follow each strand across the join, including fractional scales.
          const {width:cols, height:rows} = c.canvas;
          for (const top of [true, false]) for (const left of [true, false]) {
            let gap = 0;
            for (let y = Math.floor(18 * rows / h); y < 82 * rows / h; y++) {
              const row = (top ? y : rows - 1 - y) * cols;
              let visible = false;
              for (let x = 0; x < 38 * cols / w; x++) {
                const col = left ? x : cols - 1 - x;
                if (fresh[4 * (row + col) + 3] >= 10) {
                  visible = true;
                  break;
                }
              }
              gap = visible ? 0 : gap + 1;
              if (gap > 4 * rows / h) {
                failures.push([id, u, "full charge corner gap", top, left]);
                break;
              }
            }
          }
        }
        const rooted = ["glitch", "warlord", "kaleidoscope", "blossom"].includes(id);
        if (id === "kaleidoscope" && u === .18) {
          // The top and bottom folds share the same geometry before rotation.
          const side = edge => {
            c.clearRect(-4, -4, w + 8, h + 8);
            Wisp.rim.band(c, id, w, 124, edge, 1, 4.23, .9, u, false, 1);
            return read();
          };
          const top = side(0), bottom = side(2);
          if (!top.some(x => x) || top.some((x, i) => x !== bottom[i]))
            failures.push([id, u, "prism folds lost symmetry"]);
        } else if (rooted && u === .18) {
          // Glyphs, flame fronts and branches stay anchored to the edge.
          if (!fresh.subarray(0, 4 * c.canvas.width).some((v, i) => i % 4 === 3 && v > 8))
            failures.push([id, u, "lost the original edge"]);
        }
        if (!rooted && u >= .18) {
          // A wave leaves the outermost pixel clean. Ignore antialiasing
          // in the last 1/255 of opacity on scaled canvas boundaries.
          const {width:cols, height:rows} = c.canvas, rim = fresh;
          for (let x = 0; x < cols; x++)
            if (rim[4*x+3] > 1 || rim[4*(cols*(rows-1)+x)+3] > 1) {
              failures.push([id, u, "horizontal border"]);
              break;
            }
          for (let y = 0; y < rows; y++)
            if (rim[4*y*cols+3] > 1 || rim[4*(y*cols+cols-1)+3] > 1) {
              failures.push([id, u, "vertical border"]);
              break;
            }
        }
        draw(true, 1, .49, 3.03);
        draw(false, 1, u, 4.23);
        const reused = read();
        if (fresh.some((b, i) => b !== reused[i])) failures.push([id, u]);
      }
    }
    // The tide turns from one band into the next at 62 design units.
    // At this fractional scale both used to paint the same physical row.
    const wide = 1098, high = 332, join = Math.floor(62 * high / 330);
    c.canvas.width = wide;
    c.canvas.height = high;
    for (const u of [0, .08, .17, .24]) {
      c.clearRect(0, 0, wide, high);
      Wisp.rim.draw(c, wide, high, "monsoon", {q : 1, phase : 4.135, beat : .55, u}, true, 1, false);
      for (const top of [true, false]) for (const left of [true, false]) {
        const pixels = c.getImageData(left ? 0 : wide - 43, top ? join - 1 : high - join - 1, 43, 2).data;
        const opacity = row => {
          let total = 0;
          for (let i = 0; i < 43; i++) total += pixels[4 * (row * 43 + i) + 3];
          return total;
        };
        const before = opacity(0), after = opacity(1);
        if (!before || Math.abs(after - before) > .2 * before)
          failures.push(["monsoon", u, "corner overlap or gap", top, left, before, after]);
      }
    }
    return failures;
  });
  assert.deepEqual(mismatches, [], "Unexpected motion or pixels retained from a previous charge");
  await finish();
  pass(kind + " · clean edges after resizing, colour changes and repeated releases");
}

async function gallery(browser, kind) {
  const {p, click, choose, mode, ready, press, traffic, finish} = await open(browser, kind);
  // Track unique posters, consumption and metadata on actual browser decoders.
  const select = i => p.evaluate(i => document.querySelectorAll("#scenes button")[i].click(), i);
  const play = () => p.evaluate(() => document.getElementById("play").click());
  const flags = () => p.evaluate(
      () =>
          [...["tour", "loop"].map(id => document.getElementById(id).getAttribute("aria-pressed")),
           document.getElementById("film").hasAttribute("src"), document.getElementById("still").hidden]);
  const clean = [ "false", "false", false, false ];
  await mode("book");
  assert(!traffic.some(s => s.endsWith(".webm")), "Opening the gallery downloaded a movie");
  const decoded = new Set();
  let frames = 0, clips = 0;
  for (const id of themes) {
    await choose(id);
    assert.equal(await p.locator("#scenes button").count(), 13);
    for (let i = 0; i < 13; i++) {
      await select(i);
      const scene = await p.evaluate(async i => {
        const poster = document.getElementById("still");
        await poster.decode();
        const entry = Wisp.catalog[document.documentElement.dataset.style].scenes[i];
        return [
          poster.naturalWidth, poster.naturalHeight,
          document.getElementById("frame").dataset.scene === entry.key,
          document.getElementById("scene").textContent === entry.name, entry.frames, entry.width, entry.height
        ];
      }, i);
      assert(scene.slice(5).every(x => x > 128 && x <= 672 && x % 2 === 0));
      assert.deepEqual(scene.slice(0, 4), [ scene[5], scene[6], true, true ], id + " poster " + i);
      assert.deepEqual(await flags(), clean);
      await play();
      await ready();
      const data = await p.evaluate(() => {
        const f = document.getElementById("film");
        return [
          f.videoWidth, f.videoHeight, Math.round(f.duration * 60), f.muted, !f.paused,
          document.getElementById("mediaError").hidden
        ];
      });
      assert.deepEqual(data, [ scene[5], scene[6], scene[4], true, true, true ], id + " movie " + i);
      if (kind === "source") {
        // Some engines omit local file: loads from Playwright request events.
        // Verify the media actually decoded for every theme and action.
        const loaded = await p.evaluate(() => ["still", "film"].map(id => document.getElementById(id).currentSrc));
        const key = await p.locator("#frame").getAttribute("data-scene");
        for (const [index, ext] of [".webp", ".webm"].entries()) {
          const expected = path.resolve(root, "docs/play/media", id, key + ext);
          assert.equal(fileURLToPath(loaded[index]), expected);
          decoded.add(loaded[index]);
        }
      }
      clips++;
      frames += scene[4];
      if (i === 1) {
        await play();
        const pos = await p.evaluate(() => document.getElementById("film").currentTime);
        await p.waitForTimeout(75);
        assert.equal(await p.evaluate(() => document.getElementById("film").currentTime), pos);
        await play();
        await p.waitForFunction(pos => document.getElementById("film").currentTime > pos, pos);
      }
    }
  }
  await press("Escape");
  assert.deepEqual(await flags(), clean);
  if (kind === "source") assert.equal(decoded.size, themes.length * 13 * 2);
  if (kind === "source" && browser.browserType() === chromium) {
    for (const ext of [".webp", ".webm"]) {
      const seen = new Set(traffic.filter(x => x.includes("media") && x.endsWith(ext)));
      assert.equal(seen.size, themes.length * 13, ext + " count");
    }
  }
  assert.equal(await p.evaluate(() => audioCheck.decoded.length), 0);
  // Accelerate a single tour on the media element. Do not alter app clocks.
  await p.evaluate(() => {
    window.movies = [];
    // One media element can emit multiple playing events while buffering.
    const seen = new WeakSet();
    document.addEventListener("playing", e => {
      if (e.target.id === "film" && !seen.has(e.target)) {
        seen.add(e.target);
        movies.push(document.getElementById("frame").dataset.scene);
        e.target.playbackRate = 3;
      }
    }, true);
  });
  await click("#tour");
  await p.waitForFunction(
      () => movies.length >= 13 && document.getElementById("tour").getAttribute("aria-pressed") === "false",
      null, {timeout : 24000});
  assert.deepEqual(
      await p.evaluate(() => movies), await p.evaluate(() => Wisp.catalog.kaleidoscope.scenes.map(s => s.key)));
  await click("#loop");
  await p.waitForFunction(() => movies.length >= 15);
  await choose("magic");
  assert.deepEqual(await flags(), clean);
  await p.evaluate(() => {
    for (let i = 0; i < 12; i++) {
      document.getElementById("tour").click();
      const buttons = document.querySelectorAll("#themes button");
      buttons[(i + 1) % buttons.length].click();
    }
  });
  await press("Escape");
  await p.waitForTimeout(180);
  assert.deepEqual(await flags(), clean);
  assert.equal(await p.getAttribute("#mediaError", "hidden"), "");
  await mode("write");
  assert(!await p.evaluate(() => document.getElementById("still").hasAttribute("src")));
  await finish();
  pass(kind + " · native posters and movies, pause, resume, loop, tour and interruption", {clips, frames});
}

async function tabs(browser, kind) {
  // A full headless Chromium is needed to create two tabs in one window.
  // Neither has access to a desktop or a network. Headless sometimes keeps
  // document.visibilityState at visible, so also test that event explicitly.
  const chrome = browser.browserType() === chromium;  // CDP is Chromium-specific.
  const real = chrome ? await chromium.launch({
    channel : "chromium",
    headless : true,
    env : {...process.env, DISPLAY : "", WAYLAND_DISPLAY : ""},
    args : [ "--mute-audio", "--disable-background-networking", "--disable-dev-shm-usage" ],
    ignoreDefaultArgs : [
      "--disable-backgrounding-occluded-windows", "--disable-background-timer-throttling",
      "--disable-renderer-backgrounding"
    ]
  }) :
                        browser;
  try {
    const {p, ctx, mode, click, ready, finish} = await open(real, kind);
    if (chrome) {
      const s = await ctx.newCDPSession(p);
      const cdp = await real.newBrowserCDPSession();
      const {targetInfo} = await s.send("Target.getTargetInfo");
      const target = await cdp.send("Target.createTarget", {
        url : "about:blank",
        browserContextId : targetInfo.browserContextId,
        newWindow : false,
        background : false
      });
      const ids = await Promise.all(
          [ targetInfo, target ].map(({targetId}) => cdp.send("Browser.getWindowForTarget", {targetId})));
      assert.equal(ids[0].windowId, ids[1].windowId);
      await s.send("Emulation.setFocusEmulationEnabled", {enabled : false});
      await p.waitForTimeout(150);
      const other = ctx.pages().find(page => page !== p);
      await p.bringToFront();
      await p.waitForFunction(() => document.hasFocus());
      await p.locator("#writing").focus();
      await p.keyboard.type("kept");
      await click("#sound");
      await mode("charge");
      await click("#gather");
      await p.waitForFunction(() => audioCheck.alive.size >= 3 && paint("rim"));
      const away = async () => {
        const blurCount = await p.evaluate(() => test.events.filter(v => v === "blur").length);
        await other.bringToFront();
        await p.waitForTimeout(150);
        assert(await p.evaluate(
            n => !document.hasFocus() && test.events.filter(v => v === "blur").length > n &&
                audioCheck.alive.size === 0 && !paint("rim") && !paint("ink") &&
                !document.getElementById("film").hasAttribute("src") &&
                document.getElementById("meter").getAttribute("aria-valuenow") === "0",
            blurCount));
        await p.bringToFront();
        await p.waitForFunction(() => document.hasFocus());
        assert.equal(await p.inputValue("#writing"), "kept");
        assert(!await p.evaluate(() => paint("rim") || audioCheck.alive.size));
      };
      await away();
      await mode("book");
      await click("#tour");
      await ready();
      await away();
      assert.equal(await p.getAttribute("#tour", "aria-pressed"), "false");
    }
    await mode("charge");
    await click("#gather");
    await p.waitForFunction(() => paint("rim"));
    await p.evaluate(() => {
      Object.defineProperty(document, "hidden", {configurable : true, value : true});
      document.dispatchEvent(new Event("visibilitychange"));
    });
    assert(!await p.evaluate(() => paint("rim") || audioCheck.alive.size));
    await p.evaluate(() => {
      delete document.hidden;
      document.dispatchEvent(new Event("visibilitychange"));
    });
    const events = await p.evaluate(() => test.events);
    await finish();
    pass(kind + " · focus loss and simulated hidden state", {tabSwitches : chrome ? 2 : 0, events});
  } finally {
    if (chrome) await real.close();
  }
}
async function main() {
  fs.mkdirSync(work, {recursive : true});
  const groups = process.argv.slice(2);
  const engine = process.env.BROWSER === "firefox" ? firefox : chromium;
  const env = {...process.env, DISPLAY : "", WAYLAND_DISPLAY : ""};
  const browser = await engine.launch({
    headless : true,
    env,
    executablePath : engine === chromium ? process.env.WISP_CHROMIUM : undefined,
    ...(engine === firefox ?
            {firefoxUserPrefs : {"media.volume_scale" : "0.0"}} :
            {args : [ "--mute-audio", "--disable-background-networking", "--disable-dev-shm-usage" ]})
  });
  try {
    output.browser = engine.name() + " " + browser.version();
    const suite = {writing, navigation, colours, palettes, links, charge, audio, controls, layout, edges, gallery, tabs};
    const kinds = process.env.ENTRIES?.split(",") || [ "source", "portable" ];
    assert(groups.every(g => Object.hasOwn(suite, g)), "Unknown check group");
    assert(kinds.length && kinds.every(k => Object.hasOwn(entries, k)), "Unknown entry");
    for (const kind of kinds)
      for (const [name, fn] of Object.entries(suite)) {
        if (!groups.length || groups.includes(name)) await fn(browser, kind);
      }
  } finally {
    await browser.close();
  }
  fs.writeFileSync(
      path.join(work, "checks-" + engine.name() + ".json"), JSON.stringify(output, null, 2) + "\n");
}
main().catch(e => {
  console.error(e);
  process.exitCode = 1
});
