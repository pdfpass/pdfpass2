import { checks, jobs } from "../lib/controller.js";
import { digest, encodeRecord, issueRevision } from "../lib/evidence.js";
export const BASE = "a".repeat(40),
  HEAD = "b".repeat(40),
  TREE = "c".repeat(40),
  MERGE = "d".repeat(40),
  POLICY = "e".repeat(40),
  PRE = "f".repeat(40);
export const now = Date.parse("2026-12-17T02:00:00Z");
export const date = (d = 0) => new Date(now + d).toISOString();
export const note = (id, login, r) => ({
  id,
  user: { login },
  updated_at: date(-100),
  body: typeof r === "string" ? r : encodeRecord(r),
});
export function fixture() {
  const repository = "isolated/fixture",
    owner = "owner",
    app = "controller[bot]",
    executor = "executor",
    verifier = "verifier";
  const c = {
    repository,
    appId: 999,
    appSlug: "controller",
    appLogin: app,
    installationId: 33,
    ownerLogins: [owner],
    verifierLogins: [verifier],
    policySha: POLICY,
    runtimeSha: BASE,
    rulesets: { quality: { id: 1, version: 4 }, update: { id: 2, version: 6 } },
  };
  const issue = {
    number: 10,
    title: "Harmless fixture",
    state: "open",
    labels: [],
    body: "## Done when\n- [ ] First line\n  and continuation\n\n## Limits\n",
  };
  const s = {
    issue: 10,
    issueRevision: issueRevision(issue),
    attempt: "fixture-1",
    branch: "docs-fixture",
    executor,
    paths: ["fixture/**"],
    nativeQa: [{ id: "native", criterion: "D1" }],
    deferrals: [],
    prerequisites: [
      {
        issue: 7,
        sha: PRE,
        tree: TREE,
        runId: 7,
        commentId: 77,
        commentDigest: digest("accepted prerequisite"),
      },
    ],
    holdReleased: true,
  };
  const times = { issuedAt: date(-10000), expiresAt: date(60000) };
  const approved = {
    schema: 1,
    kind: "authorization",
    authorizationId: "FIXTURE-1",
    authorityIssue: 2,
    actor: owner,
    active: true,
    hold: false,
    pause: false,
    allowIntegration: true,
    allowPostIntegration: true,
    allowClosure: false,
    policySha: POLICY,
    repository,
    destination: "main",
    maxConcurrent: 1,
    maxAttempts: 1,
    maxPrs: 1,
    maxCorrections: 0,
    externalSpend: 0,
    slots: [s],
    ...times,
  };
  const g = { ...approved, authorityComment: 20 };
  const b = {
    schema: 1,
    repository,
    issue: 10,
    issueRevision: s.issueRevision,
    authorizationId: g.authorizationId,
    authorizationRevision: digest(g),
    policySha: POLICY,
    attempt: s.attempt,
    pr: 11,
    branch: s.branch,
    headSha: HEAD,
    baseSha: BASE,
    tree: TREE,
    ...times,
  };
  const claim = { ...b, kind: "claim", actor: executor },
    v = {
      ...b,
      kind: "verdict",
      actor: verifier,
      executorLogin: executor,
      verdict: "VERIFIED",
      criteria: [
        { id: "D1", text: "First line\n  and continuation", result: "PASS", evidence: ["url/report"] },
      ],
      nativeQa: [{ id: "native", criterion: "D1", result: "PASS", evidence: ["url/native"] }],
      requiredChecks: checks.map(([name, appId], i) => ({
        name,
        appId,
        checkRunId: i + 1,
        conclusion: "success",
      })),
      review: { checkRunId: 1, summaryCommentId: 30, summaryUpdatedAt: date(-100) },
    };
  const pr = {
    number: 11,
    title: "Fixture",
    body: "Refs #10",
    draft: false,
    state: "open",
    merged: false,
    merge_commit_sha: MERGE,
    user: { login: executor },
    base: { ref: "main", sha: BASE, repo: { full_name: repository } },
    head: { ref: s.branch, sha: HEAD, repo: { full_name: repository } },
    changed_files: 1,
    commits: 1,
  };
  const runs = checks.map(([name, id], i) => ({
    id: i + 1,
    name,
    app: { id },
    head_sha: HEAD,
    status: "completed",
    conclusion: "success",
    started_at: date(-1000),
    completed_at: date(),
  }));
  const summary = note(
    30,
    "kilo-code-bot[bot]",
    `<!-- kilo-review -->\nStatus: No Issues Found\nOverall: NO MATERIAL FINDINGS\nBase: ${BASE}\nCandidate: ${HEAD}`,
  );
  const db = {
    2: [note(20, owner, approved)],
    7: [note(77, owner, "accepted prerequisite")],
    10: [note(21, executor, claim), note(22, verifier, v)],
    11: [summary],
  };
  const quality = {
    type: "required_status_checks",
    parameters: {
      strict_required_status_checks_policy: true,
      required_status_checks: [...checks, ["Acceptance Gate", 999]].map(([context, integration_id]) => ({
        context,
        integration_id,
      })),
    },
  };
  const rules = [
    ...["deletion", "non_fast_forward", "pull_request"].map((type) => ({ type })),
    quality,
    { type: "update" },
  ].map((r, i) => ({
    ...r,
    ruleset_id: i === 4 ? 2 : 1,
    ruleset_source: repository,
    ruleset_source_type: "Repository",
  }));
  const snapshot = structuredClone;
  const a = {
    mainSha: BASE,
    merges: 0,
    issue: async () => snapshot(issue),
    comments: async (n) => snapshot(db[n] || []),
    pull: async () => snapshot(pr),
    branchPrs: async (branch) => (branch === s.branch ? [pr] : []),
    commit: async (sha) => ({
      sha,
      parents: [{ sha: BASE }, { sha: HEAD }],
      commit: { tree: { sha: TREE } },
    }),
    main: async () => a.mainSha,
    files: async () => [{ filename: "fixture/demo" }],
    commits: async () => [{ commit: { message: "harmless" } }],
    closing: async () => 0,
    checks: async () => snapshot(runs),
    rules: async () => snapshot(rules),
    ruleset: async (id) => ({
      id,
      source: repository,
      source_type: "Repository",
      enforcement: "active",
      target: "branch",
      rules: id === 2 ? [{ type: "update" }] : rules.slice(0, 4),
    }),
    versions: async (id) => [{ version_id: id === 1 ? 4 : 6 }],
    runs: async (sha) => [
      {
        id: sha === PRE ? 7 : 42,
        run_attempt: 1,
        path: ".github/workflows/verification.yml",
        head_sha: sha,
        head_branch: "main",
        event: "push",
        status: "completed",
        conclusion: "success",
      },
    ],
    prRuns: async () => [
      {
        id: 50,
        run_number: 10,
        run_attempt: 1,
        path: ".github/workflows/verification.yml",
        event: "pull_request",
        head_branch: s.branch,
        head_repository: { full_name: repository },
        head_sha: HEAD,
        status: "completed",
        conclusion: "success",
      },
    ],
    jobs: async (r) =>
      [...jobs, "Kilo review gate"].map((name) => ({
        name,
        id: runs.find((x) => x.name === name)?.id,
        run_id: r.id,
        head_sha: r.head_sha,
        status: "completed",
        conclusion: name === "Kilo review gate" && r.event === "push" ? "skipped" : "success",
      })),
    note: async (n, text) => {
      const x = note(80, app, text);
      db[n].push(x);
      return x;
    },
    edit: async (id, text) => {
      const x = db[10].find((i) => i.id === id);
      x.body = text;
      return x;
    },
    gate: async (head_sha, external_id) => {
      const x = {
        name: "Acceptance Gate",
        app: { id: 999 },
        id: 81,
        head_sha,
        external_id,
        status: "in_progress",
      };
      runs.push(x);
      return x;
    },
    finish: async (id, conclusion) =>
      Object.assign(
        runs.find((r) => r.id === id),
        { status: "completed", conclusion },
      ),
    merge: async (n, head) => {
      if (n !== 11 || head !== HEAD) throw Error("wrong merge");
      a.merges++;
      pr.merged = true;
      pr.state = "closed";
      pr.merged_by = { login: app };
      a.mainSha = MERGE;
      return { merged: true, sha: MERGE };
    },
  };
  const ctx = { api: a, c, g, clock: () => now };
  const save = () => {
    db[10][0].body = encodeRecord(claim);
    db[10][1].body = encodeRecord(v);
  };
  return { ctx, a, c, g, s, v, claim, save, pr, runs, issue, db, rules };
}
