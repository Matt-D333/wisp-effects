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
    args: ["--disable-background-networking", "--disable-breakpad", "--disable-dev-shm-usage"],
  });
  try {
    const errors = [],
      outside = [];
    const page = await browser.newPage({ viewport: { width: 1250, height: 865 }, reducedMotion: "reduce" });
    page.on("pageerror", (e) => errors.push(e.message));
    await page.route("**/*", (route) => {
      const s = route.request().url();
      if (s.startsWith("file:") || s.startsWith("data:")) return route.continue();
      outside.push(s.slice(0, 28));
      return route.abort();
    });
    await page.goto(pathToFileURL(path.resolve("Moonsteel.html")).href);
    const selected = page.locator(".slot[aria-pressed=true]");
    await selected.waitFor({ timeout: 5000 });
    assert.equal(await page.locator(".slot").count(), 5);
    assert.equal(await page.locator("#motion").isVisible(), false);
    const pad = page.locator("#pad");
    await page.screenshot({ path: "../proof/choices.png", fullPage: true });
    for (const name of ["Magic", "Warlord", "Glitch", "Blossom", "Kaleidoscope"]) {
      assert.equal(await selected.count(), 1);
      assert((await page.locator("#native").textContent()).startsWith(name + ".cur"));
      const image = await pad.evaluate(async (node) => {
        const css = getComputedStyle(node).cursor;
        const match = css.match(/^url\("(.+)"\) (\d+) (\d+), auto$/);
        if (!match) throw Error("Missing hotspot on practice grid");
        const icon = new Image();
        icon.src = match[1];
        await icon.decode();
        return [icon.naturalWidth, icon.naturalHeight, Number(match[2]), Number(match[3])];
      });
      const tip = name === "Glitch" ? 16 : 0;
      assert.deepEqual(image, [32, 32, tip, tip]);
      await page.keyboard.press("ArrowRight");
    }
    assert.equal(await selected.innerText(), "Magic");
    await page.keyboard.press("ArrowLeft");
    assert.equal(await selected.innerText(), "Kaleidoscope");
    for (const width of [930, 768, 601, 570, 480, 390, 350, 320]) {
      await page.setViewportSize({ width, height: 820 });
      if (width === 390) await page.screenshot({ path: "../proof/choices-phone.png", fullPage: true });
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    }
    await page.setViewportSize({ width: 1250, height: 865 });
    await page.locator("#roles").click();
    assert.equal(await page.locator(".slot").count(), 17);
    const x = () => page.locator("#large").evaluate((e) => e.toDataURL());
    const first = await x();
    assert.equal(await page.locator("#motion").innerText(), "Play");
    await page.screenshot({ path: "../proof/gallery.png", fullPage: true });
    const labels = new Set();
    for (let i = 0; i < 17; i++) {
      await page.locator(".slot").nth(i).click();
      labels.add(await page.locator("#label").innerText());
      assert.equal(await selected.count(), 1);
      assert((await x()).length > 3900);
    }
    assert.equal(labels.size, 17);
    await page.keyboard.press("ArrowRight");
    assert.equal(await x(), first);
    await page.locator("#motion").click();
    await page.waitForTimeout(310);
    assert.notEqual(await x(), first);
    await page.locator("#motion").click();
    const stopped = await x();
    await page.waitForTimeout(170);
    assert.equal(await x(), stopped);
    await page.locator("#tone").click();
    assert.equal(await page.locator("#tone").innerText(), "Dark velvet");
    for (let width of [930, 768, 480, 390, 350, 320]) {
      await page.setViewportSize({ width, height: 820 });
      if (width === 390) await page.screenshot({ path: "../proof/gallery-phone.png", fullPage: true });
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    }
    await page.locator("#wildfire").click();
    assert.equal(await page.locator(".slot").count(), 17);
    const fire = await x();
    assert.notEqual(fire, first);
    assert.equal(await page.locator("#label").innerText(), "Firebrand");
    assert((await page.locator("#native").textContent()).startsWith("Wildfire/Arrow.ani"));
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    await page.setViewportSize({ width: 1250, height: 865 });
    await page.locator("#tone").click();
    await page.screenshot({ path: "../proof/wildfire.png", fullPage: true });
    const fireLabels = new Set();
    for (const b of await page.locator(".slot").all()) {
      await b.click();
      fireLabels.add(await page.locator("#label").innerText());
      assert((await page.locator("#native").textContent()).startsWith("Wildfire/"));
      assert((await x()).length > 3900);
    }
    assert.equal(fireLabels.size, 17);
    await page.keyboard.press("ArrowRight");
    assert.equal(await x(), fire);
    await page.locator("#motion").click();
    await page.waitForTimeout(310);
    assert.notEqual(await x(), fire);
    await page.locator("#themes").click();
    assert.equal(await selected.innerText(), "Magic");
    assert.deepEqual(errors, []);
    assert.deepEqual(outside, []);
    console.log(
      "All five theme pointers, grid hotspots, two sets of 17 roles, animation, reduced motion, keyboard and narrow screens passed.",
    );
  } finally {
    await browser.close();
  }
})().catch((e) => {
  console.error(String(e).slice(0, 350));
  process.exitCode = 1;
});
