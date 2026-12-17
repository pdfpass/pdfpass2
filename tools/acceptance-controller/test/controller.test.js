import test from "node:test";
import assert from "node:assert/strict";
import { evaluate, processIssue } from "../lib/controller.js";
import { decodeRecord, encodeRecord, digest, issueRevision } from "../lib/evidence.js";
import { dispatch } from "../dispatch.js";
import { fixture, BASE, HEAD, MERGE, date, note } from "./fixtures.js";
const integrate = (f) => processIssue(f.ctx, 10, { verdictId: 22 });
const post = (f) => processIssue(f.ctx, 10, { postRun: { id: 42, run_attempt: 1 } });
const manual = (f) => processIssue(f.ctx, 10, { manual: true });
for (const [name, mutate] of Object.entries({
  "missing authority": (f) => f.db[2].pop(),
  "superseded authority": (f) => {
    const g = decodeRecord(f.db[2][0].body);
    g.pause = true;
    f.db[2][0].body = encodeRecord(g);
  },
  "unnamed grant": (f) => (f.g.authorizationId = ""),
  "invalid revision": (f) => (f.v.authorizationRevision = null),
  "owner stop": (f) =>
    f.db[10].push(
      note(40, "owner", { schema: 1, kind: "stop", actor: "owner", authorizationId: f.g.authorizationId }),
    ),
  "paused grant": (f) => (f.g.pause = true),
  "expired claim": (f) => (f.claim.expiresAt = date(-1)),
  "exhausted budget": (f) => (f.g.maxAttempts = 0),
  "duplicate claim": (f) => f.db[10].push(f.db[10][0]),
  "reused PR slot": (f) => (f.a.branchPrs = async () => [f.pr, f.pr]),
  "different task branch": (f) => (f.pr.head.ref = "unapproved"),
  "wrong delivery actor": (f) => (f.pr.user.login = "stranger"),
  "claim on other repo": (f) => (f.claim.repository = "other/repo"),
  "truncated diff": (f) => (f.pr.changed_files = 3001),
  "renamed forbidden file": (f) =>
    (f.a.files = async () => [{ filename: "fixture/demo", previous_filename: "outside", status: "renamed" }]),
  "wrong scope": (f) => (f.a.files = async () => [{ filename: "secret" }]),
  "unapproved experiment": (f) => f.issue.labels.push({ name: "experiment" }),
  "missing prerequisite": (f) => (f.db[7] = []),
  "failed main CI": (f) => {
    const runs = f.a.runs;
    f.a.runs = async (sha) => (await runs(sha)).map((r) => ({ ...r, conclusion: "cancelled" }));
  },
  "forged verdict": (f) => (f.db[10][1].user.login = "stranger"),
  "self issued": (f) => (f.v.actor = f.s.executor),
  "rejected verdict": (f) => (f.v.verdict = "REJECTED"),
  "duplicate verdict": (f) => f.db[10].push(f.db[10][1]),
  "changed spec": (f) => (f.issue.body += "material change"),
  "changed head": (f) => (f.v.headSha = BASE),
  "changed base": (f) => (f.v.baseSha = HEAD),
  "changed policy": (f) => (f.v.policySha = HEAD),
  "changed tree": (f) => (f.v.tree = HEAD),
  "abbreviated criterion": (f) => (f.v.criteria[0].text = "First line"),
  "empty criterion evidence": (f) => (f.v.criteria[0].evidence = []),
  "incomplete native QA": (f) => (f.v.nativeQa = []),
  "unsupported native deferral": (f) => (f.v.nativeQa[0].result = "DEFERRED"),
  "failed native QA": (f) => (f.v.nativeQa[0].result = "FAIL"),
  "missing check": (f) => f.runs.pop(),
  "failed check": (f) => (f.runs[0].conclusion = "failure"),
  "skipped check": (f) => (f.runs[0].conclusion = "skipped"),
  "neutral check": (f) => (f.runs[0].conclusion = "neutral"),
  "wrong check source": (f) => (f.runs[0].app.id = 1),
  "superseded check": (f) => f.runs.push({ ...f.runs[0], id: 70, status: "queued" }),
  "stale nested SHA": (f) => (f.v.requiredChecks[0].headSha = BASE),
  "wrong conversation": (f) => f.db[10].push(f.db[11].pop()),
  "later review summary": (f) => f.db[11].push({ ...f.db[11][0], id: 88, updated_at: date() }),
  "review from previous run": (f) => (f.runs[0].started_at = date()),
  "adverse summary": (f) => (f.db[11][0].body += "\n| WARNING | 1 |"),
  "wrong ruleset version": (f) => (f.a.versions = async () => []),
  "ruleset excludes main": (f) => f.rules.pop(),
  "quality bypass": (f) => {
    const get = f.a.ruleset;
    f.a.ruleset = async (id) => ({ ...(await get(id)), bypass_actors: [{ actor_id: 2 }] });
  },
  "wrong required source": (f) => (f.rules[3].parameters.required_status_checks[0].integration_id = 0),
  "non-strict checks": (f) => (f.rules[3].parameters.strict_required_status_checks_policy = false),
  "closing link": (f) => (f.a.closing = async () => 1),
  "closing keyword in commit": (f) => (f.a.commits = async () => [{ commit: { message: "Fixes #10" } }]),
  "wrong merge parents": (f) => {
    const get = f.a.commit;
    f.a.commit = async (sha) => ({ ...(await get(sha)), parents: [] });
  },
  "forged acceptance gate": (f) => f.runs.push({ name: "Acceptance Gate", app: { id: 1 } }),
}))
  test(`deny: ${name}`, async () => {
    const f = fixture();
    mutate(f);
    f.save();
    await assert.rejects(integrate(f));
    assert.equal(f.a.merges, 0);
    assert.equal(
      f.db[10].some((x) => x.user.login === f.c.appLogin),
      false,
    );
  });

// Reproduce a newly approved fixture grant, not an edit to a live authority.
function rebind(f) {
  const { authorityComment, ...approved } = f.g;
  f.db[2][0].body = encodeRecord(approved);
  for (const r of [f.v, f.claim])
    Object.assign(r, { authorizationRevision: digest(f.g), issueRevision: f.s.issueRevision });
  f.save();
}
test("authorization-wide ledger denies another executor on the next eligible issue", async () => {
  const f = fixture();
  const next = { ...f.s, issue: 12, branch: "docs-next", executor: "other-executor", attempt: "fixture-2" };
  f.g.slots.push(next);
  f.g.maxAttempts = f.g.maxPrs = 2;
  rebind(f);
  await evaluate(f.ctx, f.s);
  f.db[12] = [
    note(100, next.executor, {
      ...f.claim,
      issue: 12,
      branch: next.branch,
      actor: next.executor,
      attempt: next.attempt,
      pr: 13,
    }),
  ];
  await assert.rejects(integrate(f), /concurrent attempt/);
  assert.equal(f.a.merges, 0);
});
test("experiment scope and hold cannot be inferred from a changed issue", async () => {
  const f = fixture();
  f.issue.labels.push({ name: "experiment" });
  f.s.issueRevision = issueRevision(f.issue);
  rebind(f);
  await assert.rejects(integrate(f), /not eligible/);
});
test("absent grant revision and wrong candidate workflow attempt fail closed", async () => {
  const f = fixture();
  const jobs = f.a.jobs;
  f.a.jobs = async (r) => (await jobs(r)).map((j) => ({ ...j, id: 900 }));
  await assert.rejects(integrate(f), /wrong Verification attempt/);
  f.a.jobs = jobs;
  f.g.authorizationId = "";
  rebind(f);
  await assert.rejects(integrate(f), /no active named/);
});
test("late stop on the authorization issue denies the entire batch", async () => {
  const f = fixture();
  f.db[2].push(
    note(32, "owner", { kind: "stop", actor: "owner", schema: 1, authorizationId: f.g.authorizationId }),
  );
  await assert.rejects(integrate(f), /owner hold/);
});
test("untrusted malformed records and issue activity do not invalidate approved spec", async () => {
  const f = fixture();
  f.issue.updated_at = date();
  f.db[10].push(note(50, "stranger", "<!-- pdfpass2-acceptance:v1 bad"));
  await evaluate(f.ctx, f.s);
});
test("workflow routes authenticated independent verdict through merge and verified push; persisted record and replay", async () => {
  const f = fixture();
  const r = await dispatch(
    f.ctx,
    { action: "created", issue: f.issue, comment: f.db[10][1] },
    "issue_comment",
  );
  assert.equal(r.state, "INTEGRATED");
  assert.equal(r.mergeActor, f.c.appLogin);
  assert.equal(r.gateId, 81);
  assert.equal(f.a.merges, 1);
  f.c.runtimeSha = MERGE;
  await dispatch(
    f.ctx,
    {
      action: "completed",
      workflow_run: {
        id: 42,
        run_attempt: 1,
        head_sha: MERGE,
        name: "Verification",
        event: "push",
        head_branch: "main",
        head_repository: { full_name: f.c.repository },
      },
    },
    "workflow_run",
  );
  const saved = decodeRecord(f.db[10].at(-1).body);
  assert.equal(saved.state, "POST-INTEGRATION VERIFIED");
  assert.deepEqual(saved.post, { runId: 42, runAttempt: 1 });
  assert.equal((await manual(f)).state, saved.state);
  assert.equal(f.a.merges, 1);
});
test("unauthenticated event cannot parse evidence or enqueue a merge", async () => {
  const f = fixture();
  await dispatch(
    f.ctx,
    {
      action: "created",
      issue: f.issue,
      comment: note(50, "attacker", "<!-- pdfpass2-acceptance:v1 garbage"),
    },
    "issue_comment",
  );
  assert.equal(f.a.merges, 0);
});
for (const [name, change] of Object.entries({
  pause: (f) =>
    f.db[10].push(
      note(45, "owner", { schema: 1, kind: "stop", actor: "owner", authorizationId: f.g.authorizationId }),
    ),
  expiry: (f) => (f.ctx.clock = () => Date.parse(date(60000))),
  verdict: (f) => {
    f.v.tree = HEAD;
    f.save();
  },
  head: (f) => (f.pr.head.sha = BASE),
}))
  test(`invalidate green gate on late ${name}`, async () => {
    const f = fixture();
    const finish = f.a.finish;
    f.a.finish = async (id, status) => {
      await finish(id, status);
      if (status === "success") change(f);
    };
    await assert.rejects(integrate(f));
    assert.equal(f.a.merges, 0);
    assert.equal(f.runs.at(-1).conclusion, "failure");
  });
test("uncertain merge and interrupted issue write reconcile without second merge", async () => {
  const f = fixture();
  const merge = f.a.merge,
    edit = f.a.edit;
  f.a.merge = async (...args) => {
    await merge(...args);
    throw Error("lost response");
  };
  f.a.edit = async () => {
    throw Error("offline");
  };
  await assert.rejects(integrate(f));
  assert.equal(f.runs.at(-1).conclusion, "success");
  f.a.edit = edit;
  f.c.runtimeSha = MERGE;
  assert.equal((await manual(f)).state, "INTEGRATED");
  assert.equal(f.a.merges, 1);
});
for (const [name, mutate] of Object.entries({
  unconfirmed: (f) => (f.a.merge = async () => ({ merged: false })),
  wrongActor: (f) => {
    const merge = f.a.merge;
    f.a.merge = async (...args) => {
      await merge(...args);
      f.pr.merged_by.login = "other";
    };
  },
}))
  test(`ambiguous integration: ${name}`, async () => {
    const f = fixture();
    mutate(f);
    await assert.rejects(integrate(f));
    await assert.rejects(manual(f));
    assert.equal(f.runs.at(-1).conclusion, "failure");
    assert.equal(decodeRecord(f.db[10].at(-1).body).state, "INTENT");
  });
for (const [name, mutate] of Object.entries({
  failed: (f) => {
    const runs = f.a.runs;
    f.a.runs = async (s) => (await runs(s)).map((r) => ({ ...r, conclusion: "failure" }));
  },
  jobs: (f) => {
    const jobs = f.a.jobs;
    f.a.jobs = async (r) => (await jobs(r)).map((j) => ({ ...j, name: "fake" }));
  },
  missing: (f) => (f.a.runs = async () => []),
  attempt: (f) => {
    const runs = f.a.runs;
    f.a.runs = async (s) => (await runs(s)).map((r) => ({ ...r, run_attempt: 2 }));
  },
  pause: (f) =>
    f.db[10].push(
      note(50, "owner", { kind: "stop", schema: 1, actor: "owner", authorizationId: f.g.authorizationId }),
    ),
}))
  test(`no post-integration credit: ${name}`, async () => {
    const f = fixture();
    await integrate(f);
    f.c.runtimeSha = MERGE;
    mutate(f);
    await assert.rejects(post(f));
    assert.equal(decodeRecord(f.db[10].find((x) => x.id === 80).body).state, "INTEGRATED");
  });
