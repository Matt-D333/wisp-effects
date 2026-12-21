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
