import test from "node:test";
import assert from "node:assert/strict";
import { loadAndValidate, integrate, verifyPostIntegration, parseCriteria } from "../lib/controller.js";
import { encodeRecord } from "../lib/evidence.js";
import { FakeGitHub, validationInput, authorization, verdict, integrationRecord, config, HEAD, MERGE, NOW } from "./fixtures.js";

async function denied(t, mutate, code) {
  const github = new FakeGitHub();
  await mutate(github);
  await assert.rejects(loadAndValidate(validationInput(github)), (error) => {
    assert.equal(error.code, code);
    return true;
  });
  assert.equal(github.mergeCalls, 0);
}

test("valid independent evidence and all seven protected sources pass", async () => {
  const github = new FakeGitHub();
  const result = await loadAndValidate(validationInput(github));
  assert.equal(result.expected.headSha, HEAD);
  assert.equal(result.verdict.actor, "independent-verifier");
  assert.equal(result.runs.length, 6);
});

test("criteria are parsed from the original issue Done when section", () => {
  assert.deepEqual(parseCriteria("## Done when\n- [ ] First\n- [x] Second\n\n## Boundaries"), [
    { id: "D1", text: "First" }, { id: "D2", text: "Second" }
  ]);
});

test("missing and stale authority fail closed", async (t) => {
  await denied(t, (g) => { g.comments = g.comments.filter((c) => c.id !== 1); }, "AMBIGUOUS_AUTHORITY");
  await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict({ authorizationUpdatedAt: "2026-12-17T01:11:00Z" })); }, "AMBIGUOUS_AUTHORITY");
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ policySha: "4".repeat(40) })); }, "STALE_POLICY");
  await denied(t, (g) => { g.comments[0].user.login = "attacker"; }, "AUTHENTICATION_MISMATCH");
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ actor: "attacker" })); g.comments[0].user.login = "attacker"; }, "UNTRUSTED_AUTHORITY");
});

test("holds, expiry and exhausted limits deny integration", async (t) => {
  for (const patch of [{ hold: true }, { pause: true }]) {
    await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization(patch)); }, "HOLD");
  }
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ expiresAt: "2026-12-17T01:59:59Z" })); }, "EXPIRED_EVIDENCE");
  await denied(t, (g) => { g.comments.push({ id: 31, user: { login: "coding-agent" }, body: encodeRecord({ kind: "claim", authorizationId: "GOV-56-001", attempt: "other", pr: 58, headSha: HEAD }) }); }, "EXHAUSTED_LIMIT");
  await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict({ prOrdinal: 2 })); }, "EXHAUSTED_LIMIT");
});

test("wrong paths, issue scope and experiment restrictions deny integration", async (t) => {
  await denied(t, (g) => { g.files.push({ filename: "src/PDFPass2.Core/PdfUtils.cs" }); }, "WRONG_SCOPE");
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ eligibleIssues: [55] })); }, "WRONG_SCOPE");
  await denied(t, (g) => {
    g.issueData.labels = [{ name: "experiment" }];
    g.comments[0].body = encodeRecord(authorization({ experiment: true, allowExperimentIntegration: false }));
  }, "EXPERIMENT_SCOPE");
});

test("absent or unverified prerequisite denies integration", async (t) => {
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ prerequisites: [] })); }, "ABSENT_PREREQUISITE");
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ prerequisites: [{ issue: 54, integrationSha: "f".repeat(40), tree: "f".repeat(40), postIntegrationRunId: 123, postIntegrationConclusion: "failure" }] })); }, "ABSENT_PREREQUISITE");
  await denied(t, (g) => { g.prerequisiteRecord.postIntegration.state = "PENDING"; }, "ABSENT_PREREQUISITE");
});

test("duplicate and concurrent evidence is ambiguous and cannot integrate", async (t) => {
  await denied(t, (g) => { g.comments.push(structuredClone(g.comments[1])); }, "AMBIGUOUS_EVIDENCE");
  await denied(t, (g) => {
    const newer = verdict({ issuedAt: "2026-12-17T01:40:00Z" });
    g.comments.push({ id: 4, user: { login: "independent-verifier" }, body: encodeRecord(newer), updated_at: "2026-12-17T01:40:00Z" });
  }, "AMBIGUOUS_EVIDENCE");
});

test("forged and self-issued verdicts are rejected", async (t) => {
  await denied(t, (g) => { g.comments[1].user.login = "attacker"; }, "AUTHENTICATION_MISMATCH");
  await denied(t, (g) => {
    g.comments[1].user.login = "coding-agent";
    g.comments[1].body = encodeRecord(verdict({ actor: "coding-agent" }));
  }, "UNTRUSTED_VERIFIER");
  await denied(t, (g) => {
    g.comments[1].user.login = config.appLogin;
    g.comments[1].body = encodeRecord(verdict({ actor: config.appLogin }));
  }, "UNTRUSTED_VERIFIER");
});

test("stale head, base, tree, issue and policy are rejected", async (t) => {
  for (const [patch, code] of [
    [{ headSha: "1".repeat(40) }, "STALE_REVISION"],
    [{ baseSha: "2".repeat(40) }, "STALE_REVISION"],
    [{ tree: "3".repeat(40) }, "STALE_REVISION"],
    [{ issueUpdatedAt: "2026-12-17T00:00:00Z" }, "STALE_ISSUE"],
    [{ policySha: "4".repeat(40) }, "STALE_POLICY"]
  ]) {
    await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict(patch)); }, code);
  }
  await denied(t, (g) => { g.mainSha = "5".repeat(40); }, "STALE_BASE");
});

test("incomplete criteria and unauthorized deferrals are rejected", async (t) => {
  await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict({ criteria: [] })); }, "INCOMPLETE_CRITERIA");
  await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict({ criteria: [{ id: "D1", text: "Controller works", result: "PASS", evidence: [] }] })); }, "INCOMPLETE_CRITERIA");
  await denied(t, (g) => { g.comments[1].body = encodeRecord(verdict({ criteria: [{ id: "D1", text: "Controller works", result: "DEFERRED" }] })); }, "UNAUTHORIZED_DEFERRAL");
});

test("missing, wrong-source, failed, skipped and neutral checks are rejected", async (t) => {
  await denied(t, (g) => { g.runs.pop(); }, "MISSING_CHECKS");
  await denied(t, (g) => { g.runs[0].app.id = 1; }, "WRONG_CHECK_SOURCE");
  for (const conclusion of ["failure", "skipped", "neutral", null]) {
    await denied(t, (g) => { g.runs[1].conclusion = conclusion; }, "FAILED_CHECK");
  }
});

test("protection bypass, wrong Acceptance Gate source and stale-base policy are rejected", async (t) => {
  await denied(t, (g) => { g.quality.bypass_actors = [{ actor_id: 1 }]; }, "PROTECTION_BYPASS");
  await denied(t, (g) => { g.quality.rules[3].parameters.required_status_checks.at(-1).integration_id = 15368; }, "PROTECTION_MISMATCH");
  await denied(t, (g) => { g.quality.rules[3].parameters.strict_required_status_checks_policy = false; }, "PROTECTION_MISMATCH");
  await denied(t, (g) => { g.update.bypass_actors[0].bypass_mode = "always"; }, "PROTECTION_BYPASS");
});

test("premature closure is never an integration side effect", async (t) => {
  await denied(t, (g) => { g.comments[0].body = encodeRecord(authorization({ allowClosure: true, closureState: "CLOSED" })); }, "PREMATURE_CLOSURE");
  const github = new FakeGitHub();
  const context = await loadAndValidate(validationInput(github));
  const result = await integrate(context, { github, config, now: NOW, runUrl: "https://example.test/run" });
  assert.equal(github.issueData.state, "open");
  assert.equal(result.integrationRecord.postIntegration.state, "PENDING");
});

test("stale review summary and duplicate claims cannot integrate", async (t) => {
  await denied(t, (g) => { g.comments.find((c) => c.id === 3).body = `Status: No Issues Found\nCandidate: ${"9".repeat(40)}\nOverall: NO MATERIAL FINDINGS`; }, "STALE_REVIEW");
  await denied(t, (g) => { g.comments.find((c) => c.id === 3).updated_at = "2026-12-17T01:28:00Z"; }, "MISSING_REVIEW");
  await denied(t, (g) => { g.comments.push(structuredClone(g.comments.find((c) => c.id === 30))); }, "AMBIGUOUS_CLAIM");
});

test("a forged Acceptance Gate from another App is rejected before merge", async (t) => {
  await denied(t, (g) => { g.runs.push({ id: 999, name: "Acceptance Gate", app: { id: 15368 }, head_sha: HEAD, status: "completed", conclusion: "success" }); }, "WRONG_CHECK_SOURCE");
});

test("integration emits one App gate, uses expected-head guard and records exact merge/tree", async () => {
  const github = new FakeGitHub();
  const context = await loadAndValidate(validationInput(github));
  const result = await integrate(context, { github, config, now: NOW, runUrl: "https://example.test/run" });
  assert.equal(github.mergeCalls, 1);
  assert.equal(github.createdChecks.length, 1);
  assert.equal(github.updatedChecks.length, 1);
  assert.equal(result.merge.sha, MERGE);
  assert.equal(result.integration.commit.tree.sha, result.expected.tree);
  assert.equal(result.integrationRecord.mergeActor, config.appLogin);
  assert.equal(result.integrationRecord.acceptanceCheckRunId, 9999);
});

test("replaying an existing Acceptance Gate cannot duplicate merge side effects", async () => {
  const github = new FakeGitHub();
  const context = await loadAndValidate(validationInput(github));
  github.runs.push({ id: 9999, name: "Acceptance Gate", app: { id: config.appId }, head_sha: HEAD, status: "completed", conclusion: "success" });
  await assert.rejects(integrate(context, { github, config, now: NOW, runUrl: "https://example.test/run" }), (error) => error.code === "DUPLICATE_OPERATION");
  assert.equal(github.mergeCalls, 0);
});

test("uncertain merge response reconciles an actually merged PR without retry", async () => {
  const github = new FakeGitHub();
  github.mergeError = new Error("socket lost");
  github.reconcileMerged = true;
  const context = await loadAndValidate(validationInput(github));
  const result = await integrate(context, { github, config, now: NOW, runUrl: "https://example.test/run" });
  assert.equal(github.mergeCalls, 1);
  assert.equal(result.merge.sha, MERGE);
});

test("unconfirmed merge fails closed without duplicate side effects", async () => {
  const github = new FakeGitHub();
  github.mergeError = new Error("socket lost");
  const context = await loadAndValidate(validationInput(github));
  await assert.rejects(integrate(context, { github, config, now: NOW, runUrl: "https://example.test/run" }), (error) => error.code === "UNCERTAIN_INTEGRATION");
  assert.equal(github.mergeCalls, 1);
  assert.equal(github.createdComments.length, 0);
  assert.equal(github.updatedChecks.at(-1).conclusion, "failure");
});

test("post-integration requires actual successful main push run and all applicable jobs", async () => {
  const github = new FakeGitHub();
  github.mainSha = MERGE;
  github.comments.push({ id: 4, user: { login: config.appLogin }, updated_at: "2026-12-17T02:00:00Z", body: `## #56 · Attempt \`56-test\` — INTEGRATED\n${encodeRecord(integrationRecord())}` });
  const result = await verifyPostIntegration({ github, config, issueNumber: 56, attempt: "56-test", now: NOW });
  assert.equal(result.record.postIntegration.state, "VERIFIED");
  assert.equal(result.run.id, 456);
  assert.equal(github.updatedComments.length, 1);
});

test("failed or missing post-integration verification cannot pass", async () => {
  for (const conclusion of ["failure", "cancelled", null]) {
    const github = new FakeGitHub();
    github.mainSha = MERGE;
    github.verificationRun.conclusion = conclusion;
    github.comments.push({ id: 4, user: { login: config.appLogin }, body: encodeRecord(integrationRecord()) });
    await assert.rejects(verifyPostIntegration({ github, config, issueNumber: 56, attempt: "56-test", now: NOW }), (error) => error.code === "POST_INTEGRATION_FAILED");
    assert.equal(github.updatedComments.length, 0);
  }
  const github = new FakeGitHub();
  github.mainSha = MERGE;
  github.verificationRun = null;
  github.comments.push({ id: 4, user: { login: config.appLogin }, body: encodeRecord(integrationRecord()) });
  await assert.rejects(verifyPostIntegration({ github, config, issueNumber: 56, attempt: "56-test", now: NOW }), (error) => error.code === "POST_INTEGRATION_MISSING");
});
