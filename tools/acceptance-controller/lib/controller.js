import {
  binding,
  criteria,
  current,
  digest,
  encodeRecord,
  insist,
  issueRevision,
  one,
  pathAllowed,
  records,
  same,
  sha,
  validateGrant,
  verifyCriteria,
} from "./evidence.js";

const portable = ["windows-2025", "ubuntu-24.04", "macos-15"].map((os) => `Portable tests (${os})`);
export const jobs = [...portable, "Windows solution and host tests"];
export const checks = [
  ["Kilo Code Review", 2193792],
  ...["Kilo review gate", ...jobs].map((n) => [n, 15368]),
];
const gateName = "Acceptance Gate";
const oneSlot = (g, n) =>
  one(
    g.slots.filter((s) => s.issue === n),
    "issue outside authorization",
  );
const bound = (g, s) => ({
  repository: g.repository,
  issue: s.issue,
  issueRevision: s.issueRevision,
  policySha: g.policySha,
  authorizationId: g.authorizationId,
  authorizationRevision: digest(g),
  attempt: s.attempt,
  branch: s.branch,
});
const operationKey = (b) =>
  digest([b.repository, b.authorizationRevision, b.attempt, b.pr, b.baseSha, b.headSha, b.tree]);
const ledger = (comments, config, attempt) =>
  records(comments, [config.appLogin], "integration").filter((x) => x.r.attempt === attempt);
const body = (r) => `## #${r.issue} · ${r.state}\n\n${encodeRecord(r)}`;

export async function verifyPush(api, commit, expectedId) {
  const run = one(await api.runs(commit), "missing or ambiguous Verification push");
  insist(
    run.event === "push" &&
      run.path === ".github/workflows/verification.yml" &&
      run.head_branch === "main" &&
      run.head_sha === commit &&
      run.status === "completed" &&
      run.conclusion === "success" &&
      Number.isSafeInteger(run.run_attempt) &&
      run.run_attempt > 0 &&
      (!expectedId || run.id === expectedId),
    "Verification push did not succeed",
  );
  const rows = (await api.jobs(run)).filter((j) => j.name !== "Kilo review gate");
  insist(
    rows.length === jobs.length &&
      jobs.every((n) =>
        rows.some(
          (j) =>
            j.name === n &&
            j.head_sha === commit &&
            j.run_id === run.id &&
            j.status === "completed" &&
            j.conclusion === "success",
        ),
      ),
    "incomplete Verification jobs",
  );
  return { runId: run.id, runAttempt: run.run_attempt };
}

async function protection(api, c) {
  const effective = await api.rules();
  for (const [role, types] of [
    ["quality", ["deletion", "non_fast_forward", "pull_request", "required_status_checks"]],
    ["update", ["update"]],
  ]) {
    const pin = c.rulesets[role];
    insist(Number.isSafeInteger(pin.id) && Number.isSafeInteger(pin.version), "missing ruleset attestation");
    const [r, history] = await Promise.all([api.ruleset(pin.id), api.versions(pin.id)]);
    insist(
      history[0]?.version_id === pin.version &&
        r.source === c.repository &&
        r.source_type === "Repository" &&
        r.target === "branch" &&
        r.enforcement === "active",
      "ruleset attestation stale",
    );
    const applied = effective.filter(
      (x) =>
        x.ruleset_id === pin.id &&
        x.ruleset_source === c.repository &&
        x.ruleset_source_type === "Repository",
    );
    insist(
      types.every((t) => applied.some((x) => x.type === t)) && (role !== "update" || r.rules.length === 1),
      "ruleset does not enforce expected rules on main",
    );
    // Read-only tokens may not see bypass_actors. The protected version pin is the
    // administrator's attestation of that exact version, not a mutable name/date.
    if ("bypass_actors" in r)
      insist(
        role === "quality"
          ? r.bypass_actors.length === 0
          : r.bypass_actors.length === 1 &&
              r.bypass_actors[0].actor_id === c.appId &&
              r.bypass_actors[0].actor_type === "Integration" &&
              r.bypass_actors[0].bypass_mode === "pull_request",
        "unexpected bypass",
      );
    if (role === "quality") {
      const p = one(
        applied.filter((x) => x.type === "required_status_checks"),
        "ambiguous status policy",
      ).parameters;
      const want = [...checks, [gateName, c.appId]];
      insist(
        p.strict_required_status_checks_policy === true &&
          p.required_status_checks.length === want.length &&
          want.every(([name, id]) =>
            p.required_status_checks.some((v) => v.context === name && v.integration_id === id),
          ),
        "quality checks differ",
      );
    }
  }
}

function review(runs, comments, v, b, c) {
  insist(
    runs.filter((r) => r.name === gateName).every((r) => r.app?.id === c.appId),
    "wrong acceptance source",
  );
  insist(v.requiredChecks?.length === checks.length, "missing checks");
  for (const [name, id] of checks) {
    const run = one(
      runs.filter((r) => r.name === name),
      "absent or ambiguous current check",
    );
    const e = one(
      v.requiredChecks.filter((x) => x.name === name),
      "check evidence absent",
    );
    insist(
      run.id === e.checkRunId &&
        run.app?.id === id &&
        id === e.appId &&
        run.head_sha === b.headSha &&
        (!("headSha" in e) || e.headSha === b.headSha) &&
        run.status === "completed" &&
        run.conclusion === "success" &&
        e.conclusion === "success",
      "stale, failed or wrong-source check",
    );
    if (name !== "Kilo Code Review") continue;
    const summary = comments
      .filter((x) => x.user.login === "kilo-code-bot[bot]" && x.body.includes("<!-- kilo-review -->"))
      .sort((a, b) => Date.parse(b.updated_at) - Date.parse(a.updated_at))[0];
    const t = Date.parse(summary?.updated_at);
    insist(
      summary &&
        summary.id === v.review.summaryCommentId &&
        summary.updated_at === v.review.summaryUpdatedAt &&
        v.review.checkRunId === run.id &&
        t >= Date.parse(run.started_at) &&
        t <= Date.parse(run.completed_at) + 120000,
      "review does not match current run",
    );
    const top = summary.body.split(/<details>|Previous Review Summaries/i)[0].replace(/[*_`]/g, "");
    insist(
      top.includes(`Base: ${b.baseSha}`) &&
        top.includes(`Candidate: ${b.headSha}`) &&
        /Status:\s*No Issues Found/i.test(top) &&
        /Overall:\s*NO MATERIAL FINDINGS/i.test(top) &&
        !/Overall:\s*MATERIAL FINDINGS|Recommendation:\s*Address before merge|(?:CRITICAL|WARNING)\s*[:|]\s*[1-9]/i.test(
          top,
        ),
      "stale or adverse review",
    );
  }
}

async function liveBoundary(ctx, s, main) {
  const { api, c, g, clock } = ctx;
  const [issue, issues, ownerNotes, ref] = await Promise.all([
    api.issue(s.issue),
    Promise.all(g.slots.map((slot) => api.comments(slot.issue))),
    api.comments(g.authorityIssue),
    api.main(),
  ]);
  const { authorityComment, ...approved } = g;
  const owner = one(
    ownerNotes.filter((x) => x.id === authorityComment && x.user.login === g.actor),
    "missing authenticated owner grant",
  );
  insist(
    same(one(records([owner], [g.actor], "authorization"), "missing authorization").r, approved),
    "owner authorization changed",
  );
  insist(
    ![ownerNotes, ...issues].some((list) =>
      records(list, c.ownerLogins, "stop").some((x) => x.r.authorizationId === g.authorizationId),
    ),
    "owner hold or pause",
  );
  insist(
    issue.state === "open" &&
      issueRevision(issue) === s.issueRevision &&
      ref === main &&
      c.runtimeSha === main,
    "issue or trusted main changed",
  );
  validateGrant(g, c, clock());
  const list = issues[g.slots.indexOf(s)];
  if (c.repository === "pdfpass/pdfpass2" && s.issue >= 39) {
    const decision = one(
      records(
        list.filter((x) => x.id === s.releaseComment),
        c.ownerLogins,
        "resume",
      ),
      "missing owner resumption decision",
    );
    const verified = one(
      records(
        list.filter((x) => x.id === s.releaseVerification),
        c.verifierLogins,
        "resume-verification",
      ),
      "missing independent resumption verification",
    );
    insist(
      [decision, verified].every(
        ({ r }) =>
          r.authorizationId === g.authorizationId &&
          r.issue === s.issue &&
          r.attempt === s.attempt &&
          r.policySha === g.policySha,
      ) &&
        decision.r.actor !== verified.r.actor &&
        decision.r.resolution &&
        verified.r.verdict === "VERIFIED" &&
        verified.r.decisionDigest === digest(decision.r),
      "stale HOLD release",
    );
  }
  return list;
}
async function authority(ctx, s, main) {
  const { api, c, g, clock } = ctx;
  const comments = new Map(
    await Promise.all(g.slots.map(async (slot) => [slot.issue, await api.comments(slot.issue)])),
  );
  const execs = g.slots.map((x) => x.executor);

  for (const slot of g.slots) {
    const list = comments.get(slot.issue);
    const stops = records(list, c.ownerLogins, "stop");
    insist(!stops.some(({ r }) => r.authorizationId === g.authorizationId), "owner hold or pause");
    const claims = records(list, execs, "claim").filter((x) => x.r.authorizationId === g.authorizationId);
    insist(
      claims.length <= 1 &&
        claims.every(
          ({ r }) =>
            r.attempt === slot.attempt &&
            r.actor === slot.executor &&
            r.branch === slot.branch &&
            r.issue === slot.issue &&
            r.authorizationRevision === digest(g),
        ),
      "conflicting grant claim",
    );
    const prs = await api.branchPrs(slot.branch);
    insist(
      prs.length <= 1 && (!prs.length || (claims.length === 1 && prs[0].number === claims[0].r.pr)),
      "unclaimed or reused PR slot",
    );
    if (slot === s) insist(prs.length === 1 && claims.length === 1, "missing candidate claim");
    if (g.slots.indexOf(slot) < g.slots.indexOf(s)) {
      const prior = one(ledger(list, c, slot.attempt), "predecessor not verified").r;
      insist(
        prior.authorizationRevision === digest(g) && prior.state === "POST-INTEGRATION VERIFIED",
        "predecessor not verified",
      );
      insist(
        same(await verifyPush(api, prior.mergeSha, prior.post.runId), prior.post),
        "stale predecessor verification",
      );
    }
    if (g.slots.indexOf(slot) > g.slots.indexOf(s))
      insist(!claims.length && !prs.length, "concurrent attempt");
  }
  return liveBoundary(ctx, s, main);
}

export async function evaluate(ctx, s) {
  const { api, c, g, clock } = ctx;
  validateGrant(g, c, clock());
  const comments = await authority(ctx, s, c.runtimeSha);
  const claim = one(
    records(comments, [s.executor], "claim").filter((x) => x.r.authorizationId === g.authorizationId),
    "claim absent",
  ).r;
  insist(Number.isSafeInteger(claim.pr) && claim.pr > 0, "invalid claim PR");
  const pr = await api.pull(claim.pr);
  insist(
    pr.number === claim.pr &&
      pr.state === "open" &&
      !pr.draft &&
      !pr.merged &&
      pr.user.login === s.executor &&
      pr.base.ref === "main" &&
      pr.base.sha === c.runtimeSha &&
      pr.base.repo.full_name === c.repository &&
      pr.head.repo.full_name === c.repository &&
      pr.head.ref === s.branch,
    "wrong PR or delivery principal",
  );
  const [head, prospective, issue, files, commits, closing, runs, prComments] = await Promise.all([
    api.commit(pr.head.sha),
    api.commit(pr.merge_commit_sha),
    api.issue(s.issue),
    api.files(pr.number),
    api.commits(pr.number),
    api.closing(pr.number),
    api.checks(pr.head.sha),
    api.comments(pr.number),
  ]);
  const b = {
    ...bound(g, s),
    pr: pr.number,
    headSha: pr.head.sha,
    baseSha: c.runtimeSha,
    tree: head.commit.tree.sha,
  };
  insist(
    sha(b.headSha) &&
      sha(b.tree) &&
      same(
        prospective.parents.map((p) => p.sha),
        [b.baseSha, b.headSha],
      ) &&
      prospective.commit.tree.sha === b.tree,
    "prospective merge differs",
  );
  insist(
    issue.state === "open" &&
      issueRevision(issue) === s.issueRevision &&
      !issue.pull_request &&
      (!issue.labels.some((l) => l.name === "experiment") || s.allowExperimentIntegration === true),
    "issue not eligible",
  );
  insist(
    files.length > 0 &&
      files.length < 3000 &&
      files.length === pr.changed_files &&
      files.every((f) =>
        [f.filename, ...(f.status === "renamed" ? [f.previous_filename] : [])].every(
          (p) =>
            pathAllowed(p, s.paths) &&
            !/^(?:\.github\/|tools\/acceptance-controller\/|docs\/(?:acceptance-controller|kilo-|legacy-issue-execution)|AGENTS\.md$|REVIEW\.md$)/i.test(
              p,
            ),
        ),
      ),
    "incomplete or unauthorized diff",
  );
  insist(
    closing === 0 &&
      commits.length === pr.commits &&
      commits.length < 250 &&
      [pr.body || "", pr.title, ...commits.map((x) => x.commit.message)].every(
        (t) =>
          !/\b(?:clos(?:e[sd]?|ing)|fix(?:e[sd]|ing)?|resolv(?:e[sd]?|ing))\s*:?\s+(?:[\w.-]+\/[\w.-]+)?(?:#\d|https?:\/\/)/i.test(
            t,
          ),
      ),
    "possible automatic issue closure",
  );
  binding(claim, b, clock());
  const { comment, r: v } = one(
    records(comments, c.verifierLogins, "verdict").filter(
      (x) => x.r.attempt === s.attempt && x.r.pr === b.pr,
    ),
    "missing or conflicting independent verdict",
  );
  binding(v, b, clock());
  insist(
    v.verdict === "VERIFIED" &&
      v.executorLogin === s.executor &&
      v.actor !== s.executor &&
      v.actor !== c.appLogin,
    "not independently verified",
  );
  verifyCriteria(v, s, criteria(issue.body));
  review(runs, prComments, v, b, c);
  const prRuns = await api.prRuns(b.headSha, b.branch);
  const latest = prRuns.sort((a, b) => b.run_number - a.run_number)[0];
  insist(
    latest?.event === "pull_request" &&
      latest.head_branch === b.branch &&
      latest.head_repository?.full_name === c.repository &&
      latest.path === ".github/workflows/verification.yml" &&
      latest.head_sha === b.headSha &&
      latest.status === "completed" &&
      latest.conclusion === "success",
    "candidate Verification did not succeed",
  );
  const verifiedJobs = await api.jobs(latest);
  for (const check of v.requiredChecks.filter((e) => e.appId === 15368)) {
    const j = one(
      verifiedJobs.filter((j) => j.name === check.name),
      "missing or ambiguous candidate Verification job",
    );
    insist(
      j.run_id === latest.id &&
        j.id === check.checkRunId &&
        j.head_sha === b.headSha &&
        j.status === "completed" &&
        j.conclusion === "success",
      "candidate check from wrong Verification attempt",
    );
  }
  await protection(api, c);
  await verifyPush(api, b.baseSha);
  for (const p of s.prerequisites) {
    insist(
      sha(p.sha) &&
        sha(p.tree) &&
        Number.isSafeInteger(p.issue) &&
        Number.isSafeInteger(p.runId) &&
        (await api.commit(p.sha)).commit.tree.sha === p.tree,
      "invalid approved prerequisite",
    );
    const pc = await api.comments(p.issue);
    const evidence = one(
      pc.filter((x) => x.id === p.commentId && [c.appLogin, ...c.ownerLogins].includes(x.user.login)),
      "missing prerequisite attestation",
    );
    insist(digest(evidence.body) === p.commentDigest, "changed prerequisite attestation");
    await verifyPush(api, p.sha, p.runId);
  }
  return {
    b,
    claim,
    v,
    verdictCommentId: comment.id,
    revision: digest([claim, v, comment.updated_at]),
    runs,
  };
}

async function mergedEvidence(api, c, r) {
  const pr = await api.pull(r.pr);
  insist(
    pr.merged &&
      pr.merged_by?.login === c.appLogin &&
      pr.base.ref === "main" &&
      pr.base.repo.full_name === c.repository &&
      pr.head.sha === r.headSha &&
      sha(pr.merge_commit_sha),
    "unconfirmed App merge",
  );
  const commit = await api.commit(pr.merge_commit_sha);
  insist(
    same(
      commit.parents.map((p) => p.sha),
      [r.baseSha, r.headSha],
    ) &&
      commit.commit.tree.sha === r.tree &&
      (await api.main()) === pr.merge_commit_sha,
    "unexpected merge ancestry/tree/destination",
  );
  return pr.merge_commit_sha;
}
async function persist(api, comment, r) {
  const text = body(r);
  const updated = await api.edit(comment.id, text);
  insist(
    updated.body === text && updated.id === comment.id && updated.user.login === r.actor,
    "integration readback failed",
  );
  return r;
}
function integrationReceipt(ctx, r, gate, mergeSha) {
  return {
    ...r,
    state: "INTEGRATED",
    gateId: gate.id,
    mergeActor: ctx.c.appLogin,
    mergeSha,
  };
}
export async function processIssue(ctx, n, { manual = false, postRun = null, verdictId = null } = {}) {
  const { api, c, g, clock } = ctx;
  const s = oneSlot(g, n);
  const entries = ledger(await api.comments(n), c, s.attempt);
  if (entries.length) {
    const { comment, r } = one(entries, "duplicate integration intents");
    insist(r.authorizationRevision === digest(g), "stale operation");
    if (r.state === "POST-INTEGRATION VERIFIED") return r;
    if (r.state === "INTENT") {
      insist(manual, "existing intent; reconcile only");
      const gate = one(
        (await api.checks(r.headSha)).filter(
          (x) => x.name === gateName && x.app?.id === c.appId && x.external_id === operationKey(r),
        ),
        "missing or ambiguous intent check",
      );
      let mergeSha;
      try {
        mergeSha = await mergedEvidence(api, c, r);
      } catch (error) {
        await api.finish(gate.id, "failure");
        throw error;
      }
      return persist(api, comment, integrationReceipt(ctx, r, gate, mergeSha));
    }
    insist(r.state === "INTEGRATED" && (manual || postRun), "not a post-integration event");
    insist((await mergedEvidence(api, c, r)) === r.mergeSha, "integration changed");
    const post = await verifyPush(api, r.mergeSha, postRun?.id);
    insist(!postRun || postRun.run_attempt === post.runAttempt, "stale workflow event");
    await authority(ctx, s, r.mergeSha);
    insist(
      same(await verifyPush(api, r.mergeSha, post.runId), post) && (await api.main()) === r.mergeSha,
      "post-integration evidence changed",
    );
    await liveBoundary(ctx, s, r.mergeSha);
    return persist(api, comment, { ...r, state: "POST-INTEGRATION VERIFIED", post });
  }
  insist(!postRun, "no integration intent");
  const x = await evaluate(ctx, s);
  insist(
    (manual || x.verdictCommentId === verdictId) && !x.runs.some((r) => r.name === gateName),
    "stale event or existing gate",
  );
  const intent = {
    schema: 1,
    kind: "integration",
    actor: c.appLogin,
    ...x.b,
    state: "INTENT",
    verdictCommentId: x.verdictCommentId,
    verifier: x.v.actor,
    checkRunIds: x.v.requiredChecks.map((r) => r.checkRunId),
    review: x.v.review,
    revision: x.revision,
  };
  const note = await api.note(n, body(intent));
  insist(note.body === body(intent) && note.user.login === c.appLogin, "intent readback failed");
  const gate = await api.gate(x.b.headSha, operationKey(x.b));
  let mergeSha;
  try {
    const fresh = await evaluate(ctx, s);
    insist(same(fresh.b, x.b) && fresh.revision === x.revision, "stale acceptance");
    await api.finish(gate.id, "success");
    const final = await evaluate(ctx, s);
    insist(same(final.b, x.b) && final.revision === x.revision, "changed evidence");
    const live = await authority(ctx, s, x.b.baseSha);
    const latest = one(
      records(live, c.verifierLogins, "verdict").filter(
        (z) => z.r.attempt === s.attempt && z.r.pr === x.b.pr,
      ),
      "changed verdict",
    );
    const claim = one(
      records(live, [s.executor], "claim").filter((z) => z.r.authorizationId === g.authorizationId),
      "changed claim",
    );
    insist(digest([claim.r, latest.r, latest.comment.updated_at]) === x.revision, "changed verdict or claim");
    for (const record of [g, claim.r, latest.r]) current(record, clock());
    // Never retry PUT. The PR, parents and destination determine the result even on transport loss.
    try {
      await api.merge(x.b.pr, x.b.headSha);
    } catch {
      /* read back below */
    }
    mergeSha = await mergedEvidence(api, c, intent);
  } catch (error) {
    await api.finish(gate.id, "failure");
    throw error;
  }
  // A lost receipt write cannot unmerge a proven integration. Leave its intent and real gate intact.
  return persist(api, note, integrationReceipt(ctx, intent, gate, mergeSha));
}
