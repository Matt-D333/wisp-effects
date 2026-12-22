// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Render a deterministic plate or preview in a blank offline page (no screenshots of windows).
const {chromium} = require(process.env.WISP_PLAYWRIGHT || "playwright");
const fs = require("node:fs");
const root = require("node:path").resolve(__dirname, "..");
const {execFileSync} = require("node:child_process");
process.chdir(root);

async function render(args) {
  const browser = await chromium.launch({args : [ "--mute-audio", "--disable-background-networking" ]});
  try {
    const page = await browser.newPage({offline : true});
    for (const file of ["catalog", "ink", "surface"]) await page.addScriptTag({path : "docs/play/" + file + ".js"});
    for (const name of await page.evaluate(() => Object.keys(Wisp.catalog)))
      await page.addScriptTag({path : "docs/play/themes/" + name + ".js"});
    if (args.includes("plates")) await page.addScriptTag({path : "spellbook/landscapes.js"});
    if (args.includes("charge")) await page.addScriptTag({path : "docs/play/charge.js"});
    fs.mkdirSync(".build/ref", {recursive : true});
    fs.mkdirSync("docs/play/images", {recursive : true});
    const themes = await page.evaluate(() => Object.keys(Wisp.catalog));
    const only = process.env.WISP_THEME;
    if (only && !themes.includes(only)) throw new Error("Unknown theme " + only);
    for (const id of themes) {
      if (only && id !== only) continue;
      if (args.includes("ink")) {
        const url = await page.evaluate(id => {
          const canvas = document.createElement("canvas");
          canvas.width = 768;
          canvas.height = 344;
          const c = canvas.getContext("2d");
          for (let i = 0; i < 8; i++) {
            const cell = {
              x : 96 + i % 4 * 192 - .56,
              y : (i < 4 ? 106 : 286) + 2.24,
              w : 28,
              h : 56,
              salt : 43,
              back : i >= 4
            };
            Wisp.ink.letter(c, id, cell, .16 + .195 * (i % 4), 1, false);
          }
          return canvas.toDataURL();
        }, id);
        fs.writeFileSync(".build/ref/" + id + "-web.png", Buffer.from(url.split(",")[1], "base64"));
      }
      if (args.includes("plates")) {
        for (const size of ["card", "valley"]) {
          const image = await page.evaluate(({id, size}) => {
            const canvas = landscape(id, size);
            if (size === "valley") {
              // Smooth alpha bands compress better than thousands of barely
              // visible specks in the far field. Keep the detailed silhouette.
              const ctx = canvas.getContext("2d");
              const buffer = ctx.getImageData(0, 0, canvas.width, canvas.height);
              const px = buffer.data;
              for (let i = 3; i < px.length; i += 4) {
                px[i] = Math.round(px[i] / 8) * 8;
                if (px[i] < 8) px[i] = 0;
              }
              ctx.putImageData(buffer, 0, 0);
            }
            return canvas.toDataURL();
          }, {id, size});
          const png = ".build/ref/" + id + "-" + size + ".png";
          fs.writeFileSync(png, Buffer.from(image.split(",")[1], "base64"));
          const card = size === "card";
          const out = "docs/play/images/" + id + "-" + size + (card ? ".jpg" : ".webp");
          const codec = card ? ["-c:v", "mjpeg", "-pix_fmt", "yuvj444p", "-q:v", "5"] :
              ["-c:v", "libwebp", "-pix_fmt", "yuva420p", "-compression_level", "6", "-quality", "78"];
          execFileSync("ffmpeg", ["-loglevel", "error", "-y", "-i", png, "-frames:v", "1", ...codec, out]);
          console.log(out, fs.statSync(out).size);
        }
      }
      if (args.includes("charge")) {
        const image = await page.evaluate(id => {
          const can = document.createElement("canvas");
          can.width = 1024;
          can.height = 768;
          const c = can.getContext("2d");
          for (let i = 0; i < 4; i++) {
            c.save();
            c.translate(0, i * 192);
            c.beginPath();
            c.rect(0, 0, 1024, 192);
            c.clip();
            c.translate(1024, 192);
            c.scale(-1, -1);
            Wisp.rim.band(c, id, 1024, 192, 2, 1, 3.30, .78, i * .205, false, 1.2);
            c.restore();
          }
          return can.toDataURL();
        }, id);
        fs.writeFileSync(".build/ref/" + id + "-edge.png", Buffer.from(image.split(",")[1], "base64"));
      }
    }
  } finally {
    await browser.close();
  }
}
render(process.argv.slice(2)).catch(e => {
  console.error(e);
  process.exitCode = 1;
});
