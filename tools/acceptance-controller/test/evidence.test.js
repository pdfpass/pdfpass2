import test from "node:test";
import assert from "node:assert/strict";
import {
  criteria,
  decodeRecord,
  encodeRecord,
  pathAllowed,
  verifyCriteria,
  validateGrant,
  digest,
} from "../lib/evidence.js";
import { GitHubClient } from "../lib/github.js";
import { trusted } from "../dispatch.js";
import { fixture, BASE, POLICY, now } from "./fixtures.js";

test("strict record framing and full multiline criteria", () => {
  assert.throws(() => decodeRecord("<!-- pdfpass2-acceptance:v1\n{}"));
  assert.throws(() => decodeRecord(encodeRecord({ schema: 1, kind: "test" }).repeat(2)));
  assert.deepEqual(criteria("## Done when\r\n- [ ] A\r\n  - B\r\n- [x] C\n## Other"), [
    { id: "D1", text: "A\n  - B" },
    { id: "D2", text: "C" },
  ]);
  assert.equal(pathAllowed("docs2/x", ["docs/**"]), false);
});
test("native deferral requires exact criterion, explicit DEFERRED and retained gate", () => {
  const f = fixture();
  const item = f.v.nativeQa[0];
  f.s.deferrals = [{ id: item.id, criterion: "D1", releaseGate: "milestone" }];
  item.releaseGate = "milestone";
  item.result = "DEFERRED";
  const check = () => verifyCriteria(f.v, f.s, criteria(f.issue.body));
  check();
  for (const result of ["FAIL", "INCONCLUSIVE"]) {
    item.result = result;
    assert.throws(check);
  }
  item.result = "DEFERRED";
  item.releaseGate = "elsewhere";
  assert.throws(check);
});
test("grant rejects slot reuse, empty identifiers, shared principals and unbounded limits", () => {
  for (const mutate of [
    (f) => (f.g.authorizationId = ""),
    (f) => f.g.slots.push(f.s),
    (f) => (f.s.executor = f.c.appLogin),
    (f) => (f.g.externalSpend = 1),
    (f) => (f.s.holdReleased = false),
  ]) {
    const f = fixture();
    mutate(f);
    assert.throws(() => validateGrant(f.g, f.c, now));
  }
});
test("preflight accepts an earlier unchanged policy pin, rejects changes and inactive authority", () => {
  const f = fixture();
  f.g.issuedAt = "2020-01-01T00:00:00Z";
  f.g.expiresAt = "2099-01-01T00:00:00Z";
  const env = {
    GITHUB_REF: "refs/heads/main",
    GITHUB_SHA: BASE,
    GITHUB_REPOSITORY: f.c.repository,
    PDFPASS2_ACCEPTANCE_RULESET_PINS: JSON.stringify(f.c.rulesets),
  };
  const calls = [];
  const git = (args) => {
    calls.push(args);
    return BASE;
  };
  const doc = encodeRecord(f.g);
  trusted(f.c, doc, env, git);
  assert.ok(calls.some((args) => args.includes("--is-ancestor") && args.includes(POLICY)));
  assert.throws(() =>
    trusted(f.c, doc, env, (args) => {
      if (args[0] === "diff") throw Error("changed");
      return BASE;
    }),
  );
  assert.throws(() => trusted(f.c, "Transition record — NOT AUTHORIZED\n" + doc, env, git));
  assert.throws(() => trusted(f.c, doc, { ...env, GITHUB_REF: "refs/heads/topic" }, git));
});
test("REST evidence is paginated, attempt and head scoped; truncated totals fail closed", async () => {
  const api = new GitHubClient("fixture", "fixture/repo");
  let paths = [];
  api.repo = async (p) => {
    paths.push(p);
    const key = p.includes("/jobs") ? "jobs" : "workflow_runs";
    return { total_count: 101, [key]: Array(p.endsWith("page=1") ? 100 : 1).fill({}) };
  };
  assert.equal((await api.jobs({ id: 9, run_attempt: 2 })).length, 101);
  assert.ok(paths.every((p) => p.includes("/runs/9/attempts/2/jobs")));
  paths = [];
  await api.runs(BASE);
  assert.ok(paths.every((p) => p.includes(`head_sha=${BASE}`)));
  api.repo = async () => ({ total_count: 2, workflow_runs: [] });
  await assert.rejects(api.runs(BASE));
});
