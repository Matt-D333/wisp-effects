// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
const { chromium } = require(process.env.WISP_PLAYWRIGHT || "playwright");
const assert = require("node:assert/strict");
const { pathToFileURL } = require("node:url");
const path = require("node:path");

(async () => {
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.WISP_CHROMIUM || undefined,
    args: ["--mute-audio", "--disable-background-networking", "--disable-dev-shm-usage"],
  });
  try {
    const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
    const errors = [],
      traffic = [];
    page.on("pageerror", (e) => errors.push(e.message.slice(0, 250)));
    page.on("console", (m) => {
      if (m.type() === "error") errors.push(m.text().slice(0, 150));
    });
    page.on("request", (r) => {
      if (!/^(file|data):/.test(r.url())) traffic.push(r.url().slice(0, 100));
    });
    await page.route("**/*", (r) => (/^(file|data):/.test(r.request().url()) ? r.continue() : r.abort()));
    await page.addInitScript(() => {
      // Count WebAudio output nodes only. Audio is never sent to a speaker.
      window.voices = [];
      window.roots = [];
      const source = AudioBufferSourceNode.prototype.start;
      AudioBufferSourceNode.prototype.start = function (...args) {
        window.voices.push(args[1]);
        if (!window.roots.includes(this.context)) window.roots.push(this.context);
        return source.apply(this, args);
      };
    });
    const go = async (file) => {
      await page.goto(pathToFileURL(file).href);
      await page.waitForSelector("#name");
      assert.equal(await page.locator("#list button").count(), 13);
      assert.equal(await page.locator("#name").innerText(), "Letter magic");
      assert.equal(await page.locator(".folio").innerText(), "Field notes · 1.20.2");
      assert.match(await page.locator(".credit").innerText(), /@Matt-D333/);
      assert.equal(await page.getAttribute("#sound", "aria-pressed"), "false");
      assert.equal(await page.locator("#gain").inputValue(), "35");
      assert.equal(await page.getAttribute("#mist", "aria-pressed"), "true");
      assert.equal(await page.locator("#pointerAudio").isChecked(), false);
      assert.equal(await page.locator("#shortcutAudio").isChecked(), false);
      const editor = page.getByRole("textbox", { name: "Try typing here" });
      assert.equal(await editor.inputValue(), "");
      assert(await editor.evaluate((el) => el === document.activeElement));
      for (const id of ["#cast", "#pips", "#phrase", "#hint"]) assert(await page.locator(id).isHidden());
      assert(await page.locator("#gather").isDisabled());
      await page.keyboard.type("a practice phrase");
      assert.equal(await editor.inputValue(), "a practice phrase");
      assert.equal(await page.evaluate(() => stored), 0);
      await page.evaluate(() => window.dispatchEvent(new Event("blur")));
      await page.waitForTimeout(150);
      await page.evaluate(() => window.dispatchEvent(new Event("focus")));
      await page.waitForTimeout(80);
      assert.equal(await page.locator("#pips .lit").count(), 0);
      assert.equal(await page.evaluate(() => window.voices.length), 0);
      assert.doesNotMatch(await page.locator("body").innerText(), /a practice phrase/i);
      assert.equal(await page.locator("#mirror").textContent(), "");
      await page.keyboard.press("Escape");
      assert.equal(await editor.inputValue(), "a practice phrase");
      await editor.evaluate((el) => el.setSelectionRange(2, 10));
      await page.keyboard.type("little");
      assert.equal(await editor.inputValue(), "a little phrase");
      await page.keyboard.press("Backspace");
      assert.equal(await editor.inputValue(), "a littl phrase");
      await page.keyboard.press("Shift+Enter");
      assert.equal(await editor.inputValue(), "a littl\n phrase");
      await page.keyboard.press("Enter");
      assert.equal(await editor.inputValue(), "a littl\n\n phrase");
      assert(await page.evaluate(() => stored === 0 && release < 0));
      await page.locator("#clear").click();
      assert.equal(await editor.inputValue(), "");
      assert.equal(await page.getAttribute("#pips", "aria-valuenow"), "0");
      const marks = await editor.evaluate((field) => {
        const point = (index) => characterCell(field, $("mirror"), $("light"), index);
        field.value = "AA\n" + "moon ".repeat(30);
        const start = point(0);
        const next = point(1);
        const line = point(3);
        const wrap = point(field.value.length - 1);
        field.value = "";
        return { start, next, line, wrap };
      });
      assert(marks.start.x < marks.next.x && marks.start.y === marks.next.y);
      assert(marks.start.y < marks.line.y && marks.line.y < marks.wrap.y);
      const glow = await editor.evaluate((el) => {
        const canvas = document.getElementById("light");
        const context = canvas.getContext("2d");
        el.value = "A";
        el.dispatchEvent(new InputEvent("input", { inputType: "insertText", data: "A" }));
        const cell = characterCell(el, document.getElementById("mirror"), canvas, 0);
        function painted() {
          context.clearRect(0, 0, canvas.width, canvas.height);
          letters.paint(performance.now() + 28, 1);
          const area = context.getImageData(cell.x - 12, cell.y - 18, 24, 42);
          return area.data.some((v) => v !== 0);
        }
        const glint = painted();
        letters.reset();
        el.dispatchEvent(new InputEvent("beforeinput", { inputType: "deleteContentBackward" }));
        el.value = "";
        el.dispatchEvent(new InputEvent("input", { inputType: "deleteContentBackward" }));
        const dust = painted();
        const afterErase = stored;
        const mobileEnter = new InputEvent("beforeinput", { inputType: "insertLineBreak", cancelable: true });
        el.dispatchEvent(mobileEnter);
        return { glint, dust, afterErase, cast: mobileEnter.defaultPrevented && stored === 0 };
      });
      assert(glow.glint && glow.dust && !glow.cast);
      assert.equal(glow.afterErase, 0);
      await page.locator("#list button", { hasText: "Starfall" }).click();
      await page.getByRole("button", { name: "Try Starfall" }).click();
      assert(await page.locator("#pips").isVisible());
      await page.keyboard.type("star light");
      await page.waitForFunction(() => document.querySelectorAll("#pips .lit").length === 10);
      await page.evaluate(() => window.dispatchEvent(new Event("blur")));
      await page.waitForTimeout(150);
      await page.evaluate(() => window.dispatchEvent(new Event("focus")));
      await page.waitForTimeout(80);
      assert.equal(await page.locator("#pips .lit").count(), 10);
      assert(await editor.evaluate((el) => {
        const mobileEnter = new InputEvent("beforeinput", { inputType: "insertLineBreak", cancelable: true });
        el.dispatchEvent(mobileEnter);
        return mobileEnter.defaultPrevented && stored === 0;
      }));
      assert.equal(await editor.inputValue(), "star light");
      await page.locator("#clear").click();
      await page.locator("#gather").click();
      await page.waitForFunction(() => document.querySelectorAll("#pips .lit").length === 1);
      await page.locator("#veil").click();
      await page.locator("#sound").click();
      await page.waitForFunction(() => window.voices.length > 0);
      await page.locator("#writing").focus();
      await page.keyboard.type("moonlight!", { delay: 45 });
      await page.waitForFunction(() => document.querySelectorAll("#pips .lit").length === 10);
      for (let i = 0; i < 6; i++) await page.keyboard.press("Backspace");
      await page.keyboard.press("Shift+Enter");
      await page.waitForTimeout(90);
      assert.equal(await page.locator("#pips .lit").count(), 10);
      assert.equal(await page.evaluate(() => window.voices.includes(14)), false);
      await page.keyboard.press("Enter");
      await page.waitForFunction(() => document.getElementById("phrase").textContent === "Starfall");
      const ids = await page.evaluate(() => window.voices.slice());
      assert(
        [2, 6, 10, 14, 16].every((v) => ids.includes(v)),
        ids.join(","),
      );
      assert(ids.includes(1.25) || ids.includes(1.625));
      await page.keyboard.press("Escape");
      const silent = () =>
        page.waitForFunction(() => window.roots.length === 1 && window.roots[0].state === "suspended", null, {
          timeout: 5200,
        });
      await silent();
      await page.focus("#writing");
      await page.keyboard.type("mist");
      await page.locator("#mist").click();
      await page.evaluate(() => { window.voices.length = 0; });
      await page.waitForTimeout(140);
      assert.equal(await page.evaluate(() => window.voices.length),0);
      assert.equal(await page.locator("#pips .lit").count(),0);
      await page.keyboard.type("light");
      await page.keyboard.press("Backspace");
      await page.keyboard.press("Enter");
      await page.waitForFunction(() => window.voices.includes(50));
      const mist = await page.evaluate(() => window.voices.slice());
      assert(mist.every((s) => s >= 36 && s < 54), mist.join(","));
      assert(mist.includes(37.25) || mist.includes(37.625));
      await page.keyboard.press("Escape");
      await page.locator("#halo").click();
      await page.evaluate(() => { window.voices.length = 0; });
      await page.focus("#writing");
      await page.keyboard.type("moonlight");
      await page.keyboard.press("Backspace");
      await page.keyboard.press("Enter");
      await page.waitForFunction(() => window.voices.includes(32));
      const halo = await page.evaluate(() => window.voices.slice());
      assert(halo.every((s) => s >= 18 && s < 36), halo.join(","));
      assert(halo.includes(19.25) || halo.includes(19.625));
      assert(halo.filter((s) => s < 19.25).length <= 2);
      await page.keyboard.press("Escape");
      await page.locator("#veil").click();
      await silent();
      // Once the device is asleep, interrupt a pending resume. The state
      // after it settles must still reflect the last Escape, in one context.
      for (let i = 0; i < 5; i++) {
        await page.focus("#writing");
        await page.keyboard.type("hi");
        await page.keyboard.press("Escape");
      }
      await page.waitForTimeout(250);
      await silent();
      await page.focus("#writing");
      await page.keyboard.type("echo", { delay: 62 });
      await page.keyboard.press("Enter");
      await page.waitForFunction(() => window.roots[0].state === "running", null, { timeout: 3000 });
      await silent();
      await page.locator("#sound").click();
      await page.keyboard.press("Escape");
      await page.waitForFunction(() => document.querySelectorAll("#pips .lit").length === 0);
      for (let i = 0; i < 3; i++) {
        await page.locator(".switches button").nth(i).click();
        assert.equal(await page.locator(".switches button[aria-pressed=true]").count(), 1);
      }
      await page.locator(".switches button").nth(1).click();
      await page.locator("#list button").first().click();
      await page.locator("#try").click();
      assert(await editor.evaluate((el) => el === document.activeElement));
      await page.locator("#clear").click();
      await page.locator("#gain").fill("22");
      assert.equal(await page.locator("#volume").innerText(), "22%");
      await page.locator("#gain").fill("35");
      await page.evaluate(() => document.activeElement.blur());
      for (const [b, d] of [
        ["help", "manual"],
        ["privacy", "about"],
      ]) {
        await page.locator("#" + b).click();
        assert.equal(await page.locator("#" + d).isVisible(), true);
        await page.keyboard.press("Escape");
        assert.equal(await page.locator("dialog:visible").count(), 0);
      }
    };
    await go(path.join(__dirname, "../docs/index.html"));
    const file = path.resolve(process.argv[2] || "Spellbook.html");
    await go(file);
    await page.screenshot({ path: "book-desktop.png", fullPage: true });
    const playing = () =>
      page.waitForFunction(
        () => {
          const film = document.getElementById("footage");
          return !film.paused && film.readyState >= 2 && film.currentTime > 0.04 && !film.hidden;
        },
        null,
        { timeout: 6500 },
      );
    await page.locator("#sound").click();
    await page.waitForFunction(() => window.voices.length > 1);
    await page.evaluate(() => (window.voices.length = 0));
    await page.locator("#list button").nth(2).click();
    await playing();
    await page.waitForTimeout(250);
    assert.equal(await page.evaluate(() => window.voices.some((v) => v >= 54)), false);
    await page.keyboard.press("Escape");
    await page.locator("#pointerAudio").check();
    await page.locator("#shortcutAudio").check();
    const accentIds = [[], [], [4,5], [6], [7], [8], [0], [2], [3], [1], [9], [], []];
    for (let i = 0; i < 13; i++) {
      await page.evaluate(() => { window.voices.length = 0; });
      await page.locator("#list button").nth(i).click();
      await playing();
      assert.equal(await page.locator("#list [aria-pressed=true]").count(), 1);
      assert.equal(await page.$eval("video", (el) => el.videoWidth), 672);
      if (i === 1) {
        await page.waitForFunction(() => window.voices.includes(14), null, { timeout: 5500 });
        await page.screenshot({ path: "book-motion.png" });
      }
      if (i === 0) {
        await page.waitForFunction(
          () => window.voices.includes(1.25) || window.voices.includes(1.625),
          null,
          { timeout: 4200 },
        );
      }
      for (const cue of accentIds[i])
        await page.waitForFunction((n) => window.voices.some((s) => Math.abs(s - 54 - n * 0.6) < 0.0001), cue, { timeout: 4200 });
      assert.equal(await page.evaluate(() => window.voices.filter((v) => v >= 54).length), accentIds[i].length);
      await page.keyboard.press("Escape");
      assert(await page.$eval("video", (v) => v.paused));
      await page.evaluate(() => document.getElementById("still").decode());
      if ([0, 7, 8, 9].includes(i)) await page.screenshot({ path: "book-" + i + ".png" });
    }
    await page.locator("#sound").click();
    await page.locator("#play").click();
    await playing();
    await page.locator("#play").click();
    assert(await page.$eval("video", (v) => v.paused));
    await page.locator("#play").click();
    await playing();
    await page.locator("#loop").click();
    assert(await page.$eval("video", (v) => v.loop));
    await page.keyboard.press("Escape");
    await page.locator("#tour").click();
    await playing();
    await page.locator("#tour").click();
    assert(await page.$eval("video", (v) => v.paused));
    await page.locator("#tour").click();
    await page.waitForFunction(
      () =>
        document.getElementById("name").textContent === "Stardust and HUD" &&
        document.getElementById("tour").getAttribute("aria-pressed") === "false",
      null,
      { timeout: 67000 },
    );
    console.log("All 13 playbacks decoded and the tour reached its last frame.");
    await page.setViewportSize({ width: 390, height: 844 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.locator("#list button").nth(2).click();
    await page.evaluate(() => document.getElementById("still").decode());
    assert.equal(await page.$eval("video", (v) => v.paused), true);
    await page.locator("#try").click();
    await page.screenshot({ path: "book-phone.png", fullPage: true });
    const writing = page.locator("#writing");
    await writing.focus();
    await page.keyboard.type("A quiet star");
    await page.keyboard.press("Enter");
    assert.equal(await writing.inputValue(), "A quiet star\n");
    assert(await page.locator("#cast").isHidden());
    await page.locator("#clear").click();
    await page.locator("#list button", { hasText: "Starfall" }).click();
    await page.getByRole("button", { name: "Try Starfall" }).click();
    await page.keyboard.type("A quiet star");
    await page.locator("#cast").click();
    await page.waitForFunction(() => document.getElementById("phrase").textContent === "Starfall");
    assert.equal(await writing.inputValue(), "A quiet star");
    await page.evaluate(() => window.dispatchEvent(new Event("pagehide")));
    assert.equal(await writing.inputValue(), "");
    for (const w of [320, 360, 375, 412, 550, 680, 820, 862, 1024, 1280, 1600]) {
      await page.setViewportSize({ width: w, height: 800 });
      assert(await page.evaluate(() => document.body.scrollWidth <= innerWidth), "Overflow " + w);
      assert(await writing.evaluate((el) => el.clientWidth >= 200 && el.clientHeight >= 80));
      assert(await page.locator(".charge").evaluate((el) => el.scrollWidth <= el.clientWidth));
    }
    assert.deepEqual(traffic, []);
    assert.deepEqual(errors, []);
    console.log(
      "Source and one-file demo passed. Sound, quiet idle, replays, Escape, reduced motion, 11 widths and offline checks passed.",
    );
  } finally {
    await browser.close();
  }
})().catch((e) => {
  console.error(String(e.stack).slice(0, 520));
  process.exitCode = 1;
});
