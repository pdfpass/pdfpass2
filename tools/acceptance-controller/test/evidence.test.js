import test from "node:test";
import assert from "node:assert/strict";
import { decodeRecord, encodeRecord, pathAllowed, stableStringify } from "../lib/evidence.js";

test("evidence encoding is deterministic and rejects malformed records", () => {
  const body = encodeRecord({ z: 1, a: { b: 2, a: 1 } });
  assert.equal(body, '<!-- pdfpass2-acceptance:v1\n{"a":{"a":1,"b":2},"z":1}\n-->');
  assert.deepEqual(decodeRecord(body), { a: { a: 1, b: 2 }, z: 1 });
  assert.equal(stableStringify([2, 1]), "[2,1]");
  assert.throws(() => decodeRecord('<!-- pdfpass2-acceptance:v1\n{bad}\n-->'), (error) => error.code === "MALFORMED_EVIDENCE");
  assert.throws(() => decodeRecord('<!-- pdfpass2-acceptance:v1\n{"a":1}'), (error) => error.code === "MALFORMED_EVIDENCE");
});

test("scope patterns are exact or explicit directory prefixes", () => {
  assert.equal(pathAllowed("docs/a.md", ["docs/**"]), true);
  assert.equal(pathAllowed("docs2/a.md", ["docs/**"]), false);
  assert.equal(pathAllowed("docs", ["docs/**"]), false);
  assert.equal(pathAllowed("AGENTS.md", ["AGENTS.md"]), true);
  assert.equal(pathAllowed("AGENTS.md.old", ["AGENTS.md"]), false);
});
