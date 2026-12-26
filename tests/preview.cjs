// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// Manual, local-only browser checks for the landing page and the repository cover.
const { chromium } = require(process.env.WISP_PLAYWRIGHT || "playwright");
const { pathToFileURL } = require("node:url");
const path = require("node:path");
const fs = require("node:fs");
const { execFileSync } = require("node:child_process");
const assert = require("node:assert/strict");
const root = path.resolve(__dirname, "..");
const folder = path.join(root, ".build", "preview");
const local = (p) => pathToFileURL(p).href;
(async () => {
  const renderCover = process.argv.includes("--cover");
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.WISP_CHROMIUM || undefined,
  });
  try {
    const p = await browser.newPage({
      viewport: { width: 1500, height: 504 }, reducedMotion: "reduce",
      deviceScaleFactor: process.argv.includes("--spotlight") ? 3 : 1,
    });
    const errors = [];
    p.on("pageerror", (e) => errors.push(e.message));
    await p.route("**/*", (r) => {
      if (/^(file:|data:)/.test(r.request().url())) return r.continue();
      errors.push("External request");
      return r.abort();
    });
    if (process.argv.includes("--spotlight")) {
      // Capture the hosted announcement at print size for the static README.
      await p.setViewportSize({width: 784, height: 770});
      await p.goto(local(path.join(root, "docs", "index.html")));
      await p.addStyleTag({content:
        "[data-page=write] .online + main .spotlight {border-radius:0;outline:none;padding:.75rem 0}" +
        ".spotlight > span {font-size:.8rem;letter-spacing:.14em}" +
        ".spotlight strong {font-size:2.15rem}"});
      await p.locator(".spotlight").screenshot({
        path: path.join(root, "docs", "showcase", "Blossom-Monsoon.jpg"), quality: 96
      });
      assert.deepEqual(errors, []);
      return;
    }
    if (process.argv.includes("--colours")) {
      // The README uses the same still, filter and preset names as the live mixer.
      await p.goto(local(path.join(root, "docs", "index.html")) + "#write/warlord");
      await p.locator("#live .colours").click();
      await p.addStyleTag({content:
        "#colours {width:500px;inset:0 auto auto 0;margin:0;padding:0;border:0;border-radius:0}" +
        "#colours .title {display:none}" +
        ".panorama {width:500px;height:168px;border:0;border-radius:0}" +
        "#colourName {font-size:42px;margin-top:20px}"});
      const pictures = [];
      for (const name of ["Original", "Glacier", "Orchid"]) {
        await p.locator("#swatches").getByText(name, {exact: true}).click();
        assert.equal(await p.textContent("#colourName"), name);
        const still = await p.locator(".panorama").screenshot();
        pictures.push("data:image/png;base64," + still.toString("base64"));
      }
      await p.setViewportSize({width: 1500, height: 168});
      await p.setContent('<body style="margin:0;display:flex;background:#0c0c14"></body>');
      await p.evaluate(images => Promise.all(images.map(src => {
        const img = new Image();
        img.src = src;
        document.body.append(img);
        return img.decode();
      })), pictures);
      assert.deepEqual(errors, []);
      await p.screenshot({path: path.join(root, "docs", "showcase", "Wildfire-colours.jpg"), quality: 96});
      return;
    }
    if (renderCover) {
      await p.goto(local(path.join(root, "tools", "cover.html")));
      await p.evaluate(() => Promise.all([...document.images].map((img) => img.decode())));
      const docs = path.join(root, "docs", "showcase");
      await p.screenshot({ path: path.join(docs, "Wisp.png") });
      if (process.argv.includes("--motion")) {
        fs.mkdirSync(path.join(root, ".build"), { recursive: true });
        const temp = fs.mkdtempSync(path.join(root, ".build", "cover-"));
        try {
          for (let i = 0; i < 136; i++) {
            await p.evaluate(frame => render(frame), (i + 101) % 136);
            await p.screenshot({ path: path.join(temp, String(i).padStart(3, "0") + ".png") });
          }
          execFileSync("ffmpeg", [
            "-nostdin", "-loglevel", "error", "-framerate", "25", "-i", path.join(temp, "%03d.png"),
            "-c:v", "libwebp_anim", "-quality", "92", "-loop", "0", "-y", path.join(docs, "Wisp-motion.webp"),
          ]);
        } finally {
          fs.rmSync(temp, { recursive: true, force: true });
        }
      }
      await p.setViewportSize({ width: 1280, height: 640 });
      await p.evaluate(() => share());
      await p.screenshot({ path: path.join(docs, "Wisp-card.jpg"), quality: 95 });
      await p.setViewportSize({ width: 1920, height: 300 });
      const themes = await p.evaluate(async () => {
        await seals();
        return Object.keys(Wisp.catalog);
      });
      assert.equal(themes.length, 6);
      for (const [i, id] of themes.entries()) {
        await p.screenshot({
          path: path.join(docs, id + ".png"),
          omitBackground: true,
          clip: { x: i * 320, y: 0, width: 320, height: 300 },
        });
      }
      await p.evaluate(() => gallery());
      const titles = await p.evaluate(() => Object.values(Wisp.catalog).map(theme => theme.title));
      assert.deepEqual(await p.locator("figcaption").allTextContents(), titles);
      for (const [name, width, height] of [["Themes", 1500, 320], ["Themes-mobile", 800, 994]]) {
        await p.setViewportSize({ width, height });
        assert(await p.locator("figure").evaluateAll(panels =>
          panels.every(panel => panel.scrollWidth <= panel.clientWidth && panel.scrollHeight <= panel.clientHeight)
        ));
        await p.screenshot({ path: path.join(docs, name + ".jpg"), quality: 95 });
      }
      assert.deepEqual(errors, []);
      return;
    }
    const home = local(path.join(folder, "START HERE.html"));
    await p.goto(home);
    await p.evaluate(() => Promise.all([...document.images].map((img) => img.decode())));
    const links = await p.locator("a").evaluateAll((list) => list.map((a) => a.href));
    assert.equal(links.length, 12);
    for (const link of links) {
      assert(link.startsWith(local(folder) + "/"));
      assert(fs.statSync(new URL(link)).isFile());
    }
    for (let w of [300, 320, 351, 375, 390, 650, 700, 820, 851, 1280, 1600]) {
      await p.setViewportSize({ width: w, height: w < 700 ? 845 : 900 });
      assert.equal(await p.evaluate(() => document.body.scrollWidth <= innerWidth), true);
      if (w === 390 || w === 1280)
        await p.screenshot({
          path: path.join(root, ".build", "tests", "preview-" + w + ".png"),
          fullPage: true,
        });
    }
    for (const section of await p.locator("summary").all()) {
      await section.click();
      assert(await section.evaluate((el) => el.parentElement.open));
      await section.click();
    }
    for (const [i, id] of [
      [0, "#title"],
      [1, "#label"],
    ]) {
      await p.locator(".choice").nth(i).click();
      await p.waitForSelector(id);
      assert.equal(await p.locator(id).innerText(), i === 0 ? "Type and erase" : "Aster");
      if (i === 0) assert(await p.getByRole("textbox", { name: "Try typing here" }).isVisible());
      await p.goto(home);
    }
    const cards = await p.locator(".themes a").evaluateAll(list => list.map(a => a.innerText));
    assert.equal(new Set(cards).size, 6);
    await p.addInitScript(() => {
      function firstCard() {
        const pressed = document.querySelector('#themes [aria-pressed="true"]');
        if (!pressed || getComputedStyle(pressed).visibility === "hidden") {
          requestAnimationFrame(firstCard);
          return;
        }
        window.openedWith = pressed.textContent;
      }
      if (location.hash.startsWith("#write/")) requestAnimationFrame(firstCard);
    });
    for (const [index, name] of cards.entries()) {
      await p.locator(".themes a").nth(index).click();
      const selected = p.locator('#themes [aria-pressed="true"]');
      await p.waitForFunction(() => document.querySelector("#writing")?.disabled === false);
      await p.waitForFunction(() => window.openedWith);
      assert.equal(await p.evaluate(() => window.openedWith), name);
      assert.equal(await selected.textContent(), name);
      assert.equal(await p.locator("#title").innerText(), "Type and erase");
      const scenes = await p.evaluate(() => Object.values(Wisp.catalog).map(theme => theme.scenes));
      const actions = scenes[0].map(item => item.name);
      assert.equal(new Set(actions).size, 13);
      assert.deepEqual(actions, [
        "Type and erase", "Text selection", "Charge and release", "Pointer trail",
        "Clicks", "Drag trail", "Scroll", "Cross displays", "Copy and paste",
        "Undo", "Save", "Switch apps", "Taskbar artwork"
      ]);
      for (const list of scenes) {
        assert.deepEqual(list.map(item => item.name), actions);
        assert(list.every(item => item.caption && item.note));
      }
      assert.equal(new Set(scenes.map(list => list.find(scene => scene.key === "seal").caption)).size, scenes.length);
      assert(await p.getByRole("textbox", { name: "Try typing here" }).isVisible());
      await p.goto(home);
    }
    assert.deepEqual(errors, []);
    console.log(
      "Welcome page opened all six themes and the cursor gallery. Eleven widths and no external requests.",
    );
  } finally {
    await browser.close();
  }
})().catch((err) => {
  console.error(err);
  process.exitCode = 1;
});
