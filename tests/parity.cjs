// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Compare the normal pace implementation with the desktop implementation.
// Run with python3 tools/build.py compare.
const assert = require("node:assert/strict");
const path = require("node:path");
const {execFileSync} = require("node:child_process");
const root = path.resolve(__dirname, "..");
global.window = global;
require("../docs/play/catalog.js");
require("../docs/play/ink.js");
require("../docs/play/surface.js");
for (const theme of Object.keys(Wisp.catalog)) require("../docs/play/themes/" + theme + ".js");
require("../docs/play/charge.js");
require("../docs/play/colours.js");

// The editor in both builds keeps the original two hues and neutral
// highlights. Exercise every artist's anchors, including zero strength.
function hue(angle) {
  const t = Math.round(angle % 60 * 255 / 60);
  return [[255,t,0],[255-t,255,0],[0,255,t],[0,255-t,255],[t,0,255],[255,0,255-t]][Math.floor(angle/60)];
}
for (const theme of Object.values(Wisp.catalog)) {
  if (!theme.palette) continue;
  const recipes = theme.palette.choices, origin = recipes[0].slice(1);
  assert.equal(recipes.length, 6);
  for (const [name, a, b, amount] of recipes) {
    const m = Wisp.paletteMatrix(origin, [a, b, amount]);
    const sample = ([r,g,b]) => m.map(([x,y,z]) => Math.max(0, Math.min(255, Math.round(r*x + g*y + b*z))));
    assert.deepEqual(sample([188,188,188]), [188,188,188], name);
    for (const i of [0, 1]) {
      const colour = hue(origin[i]);
      const grey = .30*colour[0] + .59*colour[1] + .11*colour[2];
      const target = hue(i ? b : a).map(c => (amount*c + (100 - amount)*grey) / 100);
      assert(sample(colour).every((v,k) => Math.abs(v - target[k]) <= .501), theme.title + " / " + name);
    }
  }
}

const operations = [];
let ms = 1000;
function step(delta, n = 0) {
  ms += delta;
  operations.push([ ms / 1000, n ]);
}
// Boundary cases around the nine-pulse minimum, interruptions, a missed
// redraw, full holds, a fast second burst, time going backwards and expiry.
for (const n of [1, 8, 9, 10, 24, 67, 256, 385]) {
  for (const delay of [0, 42, 201, 525, 987, 1530, 3400, 6321]) {
    for (let i = 0; i < n; i++) {
      step(19, 1);
      step(16);
      if (i % 11 === 10) step(128);
    }
    step(delay, -1);
  }
}
step(16, 6);
step(-20, 2);
step(0, -1);
for (let i = 0; i < 1800; i++) {
  step(i % 181 === 0 ? 255 : 16, i % 3 === 0 ? 1 : 0);
}
for (const dt of [10, 400, 810, 510, 2770, 1700]) step(dt);
step(2, -1);

const raw = execFileSync(path.join(root, ".build/WebRender.exe"), [ "charge" ], {
  cwd : root,
  encoding : "utf8",
  input : operations.map(item => item.join(" ")).join("\n") + "\n",
  maxBuffer : 6 * 1024 * 1024
});
const expected = raw.trim().split(/\r?\n/);
assert.equal(expected.length, operations.length);
const charge = new Wisp.rim.Charge();
let worst = 0, releases = 0;
for (const [i, [ t, n ]] of operations.entries()) {
  let spent = 0;
  if (n === -1) {
    spent = charge.spend(t);
    if (spent > 0) releases++;
  } else
    charge.advance(t, n);
  const values = [ charge.power, charge.beat, charge.phase, Number(charge.armed), spent ];
  const native = expected[i].trim().split(" ").map(Number);
  for (const [j, value] of values.entries()) {
    const delta = Math.abs(value - native[j]);
    assert(delta < 1e-9, "Mismatch at " + i + " field " + j + " (" + value + " vs " + native[j] + ")");
    worst = Math.max(worst, delta);
  }
}
assert(releases > 0);
console.log(JSON.stringify({
  states : operations.length,
  releases,
  fields : [ "power", "beat", "phase", "armed", "spent" ],
  maxAbsError : worst
}));
