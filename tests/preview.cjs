// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// Manual, local-only browser checks for the landing page and the repository cover.
const { chromium } = require(process.env.WISP_PLAYWRIGHT || "playwright");
const { pathToFileURL } = require("node:url");
const path = require("node:path");
const fs = require("node:fs");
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
    const p = await browser.newPage({ viewport: { width: 1500, height: 504 }, reducedMotion: "reduce" });
    const errors = [];
    p.on("pageerror", (e) => errors.push(e.message));
    await p.route("**/*", (r) => {
      if (/^(file:|data:)/.test(r.request().url())) return r.continue();
      errors.push("External request");
      return r.abort();
    });
    if (renderCover) {
      await p.goto(local(path.join(root, "tools", "cover.html")));
      await p.evaluate(() => Promise.all([...document.images].map((img) => img.decode())));
      await p.screenshot({ path: path.join(root, "docs", "Wisp.png") });
      assert.deepEqual(errors, []);
      return;
    }
    const home = local(path.join(folder, "START HERE.html"));
    await p.goto(home);
    await p.evaluate(() => Promise.all([...document.images].map((img) => img.decode())));
    const links = await p.locator("a").evaluateAll((list) => list.map((a) => a.href));
    assert.equal(links.length, 5);
    for (const link of links) {
      assert(link.startsWith(local(folder) + "/"));
      assert(fs.statSync(new URL(link)).isFile());
    }
    for (let w of [320, 375, 390, 700, 820, 1280, 1600]) {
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
      [0, "#name"],
      [1, "#label"],
    ]) {
      await p.locator(".choice").nth(i).click();
      await p.waitForSelector(id);
      assert.equal(await p.locator(id).innerText(), i === 0 ? "Letter magic" : "Aster");
      if (i === 0) assert(await p.getByRole("textbox", { name: "Try typing here" }).isVisible());
      await p.goto(home);
    }
    assert.deepEqual(errors, []);
    console.log(
      "Preview and gallery links passed. Five local files, seven layout widths and no external requests.",
    );
  } finally {
    await browser.close();
  }
})().catch((err) => {
  console.error(err);
  process.exitCode = 1;
});
