import { createHash } from "node:crypto";
import {
  EvidenceError, assert, decodeRecord, encodeRecord, fail, isSha,
  pathAllowed, validateAuthorization, validateVerdict
} from "./evidence.js";

export const ACCEPTANCE_GATE = "Acceptance Gate";
export const RECORD_MARKER = "pdfpass2-acceptance:v1";

export function parseCriteria(issueBody) {
  const section = issueBody.match(/(?:^|\n)## Done when\s*\n([\s\S]*?)(?=\n## |$)/i)?.[1];
  assert(section, "INCOMPLETE_CRITERIA", "Issue has no Done when section");
  const criteria = [...section.matchAll(/^- \[[ xX]\] (.+)$/gm)].map((match, index) => ({
    id: `D${index + 1}`,
    text: match[1].trim()
  }));
  assert(criteria.length > 0, "INCOMPLETE_CRITERIA", "Issue has no acceptance criteria");
  return criteria;
}

export function selectRecord(comments, kind, expected) {
  const matches = comments.map((comment) => ({ comment, record: decodeRecord(comment.body) }))
    .filter(({ record }) => record?.kind === kind && record.attempt === expected.attempt && record.pr === expected.pr);
  assert(matches.length === 1, "AMBIGUOUS_EVIDENCE", `Expected exactly one ${kind} record for attempt/PR; found ${matches.length}`);
  return matches[0];
}

export function selectAuthorization(comments, expected) {
  const matches = comments.map((comment) => ({ comment, record: decodeRecord(comment.body) }))
    .filter(({ record }) => record?.kind === "authorization" && record.authorizationId === expected.authorizationId && record.authorizationUpdatedAt === expected.authorizationUpdatedAt);
  assert(matches.length === 1, "AMBIGUOUS_AUTHORITY", "Expected exactly one current authorization record");
  return matches[0];
}

function validateProtection(rulesets, config) {
  const active = rulesets.filter((item) => item.enforcement === "active" && item.conditions?.ref_name?.include?.includes("~DEFAULT_BRANCH"));
  const quality = active.find((item) => item.name === config.qualityRulesetName);
  const update = active.find((item) => item.name === config.updateRulesetName);
  assert(quality && update, "PROTECTION_UNAVAILABLE", "Required active quality/update rulesets are absent");
  const ruleTypes = new Set(quality.rules.map((rule) => rule.type));
  for (const type of ["deletion", "non_fast_forward", "pull_request", "required_status_checks"]) {
    assert(ruleTypes.has(type), "PROTECTION_MISMATCH", `Quality ruleset lacks ${type}`);
  }
  const required = quality.rules.find((rule) => rule.type === "required_status_checks").parameters;
  assert(required.strict_required_status_checks_policy === true, "PROTECTION_MISMATCH", "Branches must be up to date before integration");
  const actualChecks = required.required_status_checks.map((item) => ({ name: item.context, appId: item.integration_id }));
  const expectedChecks = [...config.requiredChecks, { name: ACCEPTANCE_GATE, appId: config.appId }];
  assert(actualChecks.length === expectedChecks.length, "PROTECTION_MISMATCH", "Required check count mismatch");
  for (const expectedCheck of expectedChecks) {
    assert(actualChecks.some((item) => item.name === expectedCheck.name && item.appId === expectedCheck.appId), "PROTECTION_MISMATCH", `Missing/wrong-source required check ${expectedCheck.name}`);
  }
  assert(quality.bypass_actors.length === 0, "PROTECTION_BYPASS", "Quality ruleset has bypass actors");
  assert(update.rules.some((rule) => rule.type === "update"), "PROTECTION_MISMATCH", "Update restriction is absent");
  assert(update.bypass_actors.length === 1 && update.bypass_actors[0].actor_id === config.appId && update.bypass_actors[0].actor_type === "Integration" && update.bypass_actors[0].bypass_mode === "pull_request", "PROTECTION_BYPASS", "Update restriction must have only the App pull_request bypass");
}

function validateChecks(runs, verdict, config) {
  for (const expected of verdict.requiredChecks) {
    const matches = runs.filter((run) => run.id === expected.checkRunId);
    assert(matches.length === 1, "MISSING_CHECKS", `Check run ${expected.checkRunId} is absent`);
    const run = matches[0];
    assert(run.name === expected.name && run.app?.id === expected.appId && run.head_sha === expected.headSha, "WRONG_CHECK_SOURCE", `Wrong check identity/source for ${expected.name}`);
    assert(run.status === "completed" && run.conclusion === "success", "FAILED_CHECK", `${expected.name} did not actually succeed`);
  }
}

function validateReview(comments, verdict, runs, headSha) {
  for (const evidence of verdict.reviewEvidence) {
    const reviewRun = runs.find((run) => run.id === evidence.checkRunId);
    assert(reviewRun?.name === "Kilo Code Review" && reviewRun.app?.id === 2193792 && reviewRun.head_sha === headSha && reviewRun.status === "completed" && reviewRun.conclusion === "success", "MISSING_REVIEW", "Native review run identity/result mismatch");
    const comment = comments.find((item) => item.id === evidence.summaryCommentId);
    assert(comment && comment.user?.login === "kilo-code-bot[bot]" && comment.updated_at === evidence.summaryUpdatedAt, "MISSING_REVIEW", "Review summary identity/revision mismatch");
    const top = (comment.body || "").split(/<details>|Previous Review Summaries/i)[0].replace(/[*_`]/g, "");
    assert(top.toLowerCase().includes(headSha.slice(0, 7)), "STALE_REVIEW", "Review summary does not identify the candidate");
    assert(/Status:\s*No Issues Found/i.test(top) && /Overall:\s*NO MATERIAL FINDINGS/i.test(top), "MATERIAL_REVIEW", "Review is not clean");
    assert(!/Recommendation:\s*Address before merge/i.test(top) && !/Overall:\s*MATERIAL FINDINGS/i.test(top), "MATERIAL_REVIEW", "Review contains material findings");
    assert(!/(?:^|\|)\s*(?:CRITICAL|WARNING)\s*[:|]\s*[1-9]\d*\b/im.test(top), "MATERIAL_REVIEW", "Review has nonzero critical/warning counts");
  }
}

function assertNoNewerEvidence(records, current, kind) {
  for (const { record } of records) {
    if (record?.kind === kind && record.attempt === current.record.attempt && record.pr === current.record.pr) {
      assert(record.issuedAt <= current.record.issuedAt, "STALE_EVIDENCE", `A newer ${kind} record exists`);
    }
  }
}

export async function loadAndValidate({ github, config, issueNumber, prNumber, attempt, executorLogin, now = Date.now(), operation = "integrate" }) {
  assert(config.repository === github.repository, "WRONG_REPOSITORY_OR_ISSUE", "Controller repository mismatch");
  const [issue, comments, pull, app] = await Promise.all([
    github.issue(issueNumber), github.issueComments(issueNumber), github.pull(prNumber), github.app()
  ]);
  const criteria = parseCriteria(issue.body);
  assert(app.id === config.appId && app.slug === config.appSlug, "IDENTITY_MISMATCH", "Installation token does not belong to the configured App");
  assert(issue.state === "open" && !issue.pull_request, "ISSUE_STATE", "Issue is not open");
  assert(pull.state === "open" && !pull.draft && !pull.merged && pull.base.ref === "main" && pull.head.repo.full_name === config.repository, "PR_STATE", "PR is not an eligible same-repository candidate");
  const expected = {
    repository: config.repository, issue: issueNumber, issueUpdatedAt: issue.updated_at,
    policySha: config.policySha, authorizationId: "", authorizationUpdatedAt: "",
    attempt, pr: prNumber, baseSha: pull.base.sha, headSha: pull.head.sha,
    tree: pull.head.commit?.tree?.sha, now, executorLogin,
    ownerLogins: config.ownerLogins, verifierLogins: config.verifierLogins,
    experiment: issue.labels.some((label) => label.name === "experiment"),
    allowClosure: operation === "close", criteria
  };
  assert(isSha(expected.baseSha) && isSha(expected.headSha), "INVALID_REVISION", "PR revision is invalid");
  const headCommit = await github.commit(expected.headSha);
  expected.tree = headCommit.commit.tree.sha;
  const main = await github.ref("main");
  assert(main.object.sha === expected.baseSha, "STALE_BASE", "PR base is not current main");
  const verdictSelection = selectRecord(comments, "verdict", expected);
  expected.authorizationId = verdictSelection.record.authorizationId;
  expected.authorizationUpdatedAt = verdictSelection.record.authorizationUpdatedAt;
  const authorizationSelection = selectAuthorization(comments, expected);
  const authorization = authorizationSelection.record;
  validateAuthorization(authorization, expected, config);
  assert(authorizationSelection.comment.user?.login === authorization.actor, "AUTHENTICATION_MISMATCH", "Authorization actor does not match authenticated comment author");
  assert(comments.filter((comment) => comment.user?.login === authorization.actor && decodeRecord(comment.body)?.kind === "authorization").length === 1, "AMBIGUOUS_AUTHORITY", "Expected one owner authorization record on the issue");
  const attemptClaims = comments.filter((comment) => comment.user?.login === expected.executorLogin && decodeRecord(comment.body)?.kind === "claim" && decodeRecord(comment.body).attempt === attempt);
  assert(attemptClaims.length === 1, "AMBIGUOUS_CLAIM", "Expected one authenticated executor claim");
  const claim = decodeRecord(attemptClaims[0].body);
  assert(claim.authorizationId === authorization.authorizationId && claim.pr === prNumber && claim.headSha === expected.headSha, "WRONG_ATTEMPT_OR_PR", "Claim does not bind the authorized PR/head");
  const attemptCount = comments.filter((comment) => comment.user?.login === expected.executorLogin && decodeRecord(comment.body)?.kind === "claim" && decodeRecord(comment.body).authorizationId === authorization.authorizationId).length;
  assert(attemptCount <= authorization.maxAttempts, "EXHAUSTED_LIMIT", "Attempt limit exhausted");
  validateVerdict(verdictSelection.record, expected, authorization, config);
  assert(verdictSelection.comment.user?.login === verdictSelection.record.actor, "AUTHENTICATION_MISMATCH", "Verdict actor does not match authenticated comment author");
  const decoded = comments.map((comment) => ({ comment, record: decodeRecord(comment.body) }));
  assertNoNewerEvidence(decoded, authorizationSelection, "authorization");
  assertNoNewerEvidence(decoded, verdictSelection, "verdict");
  for (const prerequisite of authorization.prerequisites) {
    const prerequisiteIssue = await github.issue(prerequisite.issue);
    const prerequisiteComments = await github.issueComments(prerequisite.issue);
    const integrated = prerequisiteComments.some((comment) => {
      const record = decodeRecord(comment.body);
      return comment.user?.login === config.appLogin && record?.kind === "integration" && record.mergeCommitSha === prerequisite.integrationSha && record.tree === prerequisite.tree && record.postIntegration?.state === "VERIFIED" && record.postIntegration.runId === prerequisite.postIntegrationRunId && record.postIntegration.conclusion === "success";
    });
    assert(prerequisiteIssue.state === "open" || prerequisiteIssue.state === "closed", "ABSENT_PREREQUISITE", "Prerequisite issue is unavailable");
    assert(integrated, "ABSENT_PREREQUISITE", "Prerequisite lacks authenticated post-integration evidence");
  }
  const [files, runs, rulesets] = await Promise.all([github.pullFiles(prNumber), github.checkRuns(expected.headSha), github.rulesets()]);
  assert(runs.filter((run) => run.name === ACCEPTANCE_GATE).every((run) => run.app?.id === config.appId), "WRONG_CHECK_SOURCE", "Acceptance Gate has an untrusted source");
  assert(files.length > 0 && files.every((file) => pathAllowed(file.filename, authorization.allowedPaths)), "WRONG_SCOPE", "Candidate contains an unauthorized path");
  assert(files.every((file) => file.status !== "renamed" || pathAllowed(file.previous_filename, authorization.allowedPaths)), "WRONG_SCOPE", "Candidate rename crosses authorized scope");
  const fullRulesets = await Promise.all(rulesets.map((item) => github.ruleset(item.id)));
  validateProtection(fullRulesets, config);
  validateChecks(runs, verdictSelection.record, config);
  validateReview(comments, verdictSelection.record, runs, expected.headSha);
  return { issue, comments, pull, app, expected, authorization, verdict: verdictSelection.record, authorizationComment: authorizationSelection.comment, verdictComment: verdictSelection.comment, files, runs, rulesets: fullRulesets };
}

export function acceptanceOutput(context, checkId) {
  const { expected, authorization, verdict } = context;
  return {
    title: "Independent acceptance verified",
    summary: `Acceptance Gate passed for ${expected.headSha}`,
    text: [
      `Repository: ${expected.repository}`,
      `Issue: ${expected.issue} (${expected.issueUpdatedAt})`,
      `Authorization: ${authorization.authorizationId} (${authorization.authorizationUpdatedAt})`,
      `Attempt: ${expected.attempt}; PR: ${expected.pr}`,
      `Base: ${expected.baseSha}`,
      `Head: ${expected.headSha}`,
      `Tree: ${expected.tree}`,
      `Verifier: ${verdict.actor}`,
      `Verdict evidence comment: ${context.verdictComment.id}`,
      `Acceptance check run: ${checkId}`
    ].join("\n")
  };
}

export async function integrate(context, { github, config, now = Date.now(), runUrl }) {
  // Re-read every mutable input after the first evaluation, immediately before the gate and merge.
  const fresh = await loadAndValidate({ github, config, issueNumber: context.expected.issue, prNumber: context.expected.pr, attempt: context.expected.attempt, executorLogin: context.expected.executorLogin, now });
  assert(fresh.issue.updated_at === context.issue.updated_at && fresh.pull.head.sha === context.pull.head.sha && fresh.pull.base.sha === context.pull.base.sha, "STALE_REVISION", "Candidate changed during acceptance");
  assert(fresh.verdictComment.updated_at === context.verdictComment.updated_at && fresh.authorizationComment.updated_at === context.authorizationComment.updated_at, "STALE_EVIDENCE", "Authority or verdict changed during acceptance");
  const currentMain = await github.ref("main");
  assert(currentMain.object.sha === fresh.expected.baseSha, "STALE_BASE", "main changed immediately before acceptance");
  const latestRuns = await github.checkRuns(fresh.expected.headSha);
  const existingGates = latestRuns.filter((run) => run.name === ACCEPTANCE_GATE);
  assert(existingGates.every((run) => run.app?.id === config.appId), "WRONG_CHECK_SOURCE", "Acceptance Gate has an untrusted source");
  assert(existingGates.length === 0, "DUPLICATE_OPERATION", "Acceptance Gate already exists; reconcile instead of replaying integration");
  validateChecks(latestRuns, fresh.verdict, config);
  validateReview(fresh.comments, fresh.verdict, latestRuns, fresh.expected.headSha);
  const gate = await github.createCheck({ headSha: fresh.expected.headSha, conclusion: "success", detailsUrl: runUrl, output: acceptanceOutput(fresh, "pending") });
  let merged;
  try {
    merged = await github.merge(fresh.expected.pr, fresh.expected.headSha);
  } catch (error) {
    const reconciled = await github.pull(fresh.expected.pr);
    if (reconciled.merged) {
      merged = { merged: true, sha: reconciled.merge_commit_sha, message: "Reconciled merged PR after uncertain response" };
    } else {
      await github.updateCheck(gate.id, { conclusion: "failure", detailsUrl: runUrl, output: { title: "Integration blocked", summary: "Merge was not confirmed; reconcile before any retry", text: "No automatic retry; inspect the sanitized controller log." } });
      fail("UNCERTAIN_INTEGRATION", "Merge was not confirmed; no automatic retry");
    }
  }
  assert(merged.merged === true && isSha(merged.sha), "UNCERTAIN_INTEGRATION", "GitHub did not confirm integration");
  const integration = await github.commit(merged.sha);
  assert(integration.commit.tree.sha === fresh.expected.tree, "INTEGRATION_TREE_MISMATCH", "Integrated tree differs from accepted tree");
  await github.updateCheck(gate.id, { conclusion: "success", detailsUrl: runUrl, output: acceptanceOutput(fresh, gate.id) });
  const integrationRecord = {
    schema: 1, kind: "integration", repository: config.repository, issue: fresh.expected.issue,
    issueUpdatedAt: fresh.expected.issueUpdatedAt, policySha: config.policySha,
    authorizationId: fresh.authorization.authorizationId, authorizationUpdatedAt: fresh.authorization.authorizationUpdatedAt,
    attempt: fresh.expected.attempt, pr: fresh.expected.pr, baseSha: fresh.expected.baseSha,
    headSha: fresh.expected.headSha, tree: fresh.expected.tree, actor: config.appLogin,
    issuedAt: new Date(now).toISOString(), expiresAt: new Date(now + 24 * 60 * 60 * 1000).toISOString(),
    verdictCommentId: fresh.verdictComment.id, acceptanceCheckRunId: gate.id,
    mergeActor: config.appLogin, mergeCommitSha: merged.sha, integrationTree: integration.commit.tree.sha,
    postIntegration: { state: "PENDING", workflow: "verification.yml", event: "push" }
  };
  const body = `## #${fresh.expected.issue} · Attempt \`${fresh.expected.attempt}\` — INTEGRATED\n\nTrusted App \`${config.appLogin}\` integrated the independently accepted candidate. Post-integration verification is pending; dependencies and closure remain blocked.\n\n${encodeRecord(integrationRecord)}`;
  const comment = await github.createIssueComment(fresh.expected.issue, body);
  return { ...fresh, gate, merge: merged, integration, integrationComment: comment, integrationRecord };
}

export async function verifyPostIntegration({ github, config, issueNumber, attempt, now = Date.now() }) {
  const [issue, comments] = await Promise.all([github.issue(issueNumber), github.issueComments(issueNumber)]);
  const integrations = comments.map((comment) => ({ comment, record: decodeRecord(comment.body) }))
    .filter(({ record }) => record?.kind === "integration" && record.attempt === attempt && record.actor === config.appLogin);
  assert(integrations.length === 1, "AMBIGUOUS_EVIDENCE", "Expected one integration record");
  const { comment, record } = integrations[0];
  assert(comment.user?.login === config.appLogin && record.repository === config.repository && record.issue === issueNumber, "AUTHENTICATION_MISMATCH", "Integration provenance mismatch");
  const main = await github.ref("main");
  assert(main.object.sha === record.mergeCommitSha, "STALE_INTEGRATION", "main has advanced; reconcile before post-integration verification");
  const integration = await github.commit(record.mergeCommitSha);
  assert(integration.commit.tree.sha === record.tree, "INTEGRATION_TREE_MISMATCH", "Integrated tree mismatch");
  const runs = await github.workflowRuns("verification.yml", "push", "main");
  const matching = runs.workflow_runs.filter((run) => run.head_sha === record.mergeCommitSha && run.event === "push" && run.name === "Verification");
  assert(matching.length === 1, "POST_INTEGRATION_MISSING", "Expected one main Verification push run");
  const run = matching[0];
  assert(run.status === "completed" && run.conclusion === "success", "POST_INTEGRATION_FAILED", "Main Verification did not succeed");
  const jobs = await github.request(github.repoPath(`/actions/runs/${run.id}/jobs?per_page=100`));
  const applicable = jobs.jobs.filter((job) => job.name !== "Kilo review gate");
  assert(applicable.length === 4 && applicable.every((job) => job.conclusion === "success" && job.head_sha === record.mergeCommitSha), "POST_INTEGRATION_FAILED", "Main Verification jobs are incomplete or unsuccessful");
  const updated = { ...record, postIntegration: { state: "VERIFIED", workflow: "verification.yml", event: "push", runId: run.id, runUpdatedAt: run.updated_at, conclusion: run.conclusion, verifiedAt: new Date(now).toISOString() } };
  const body = comment.body.replace(/## .*? — INTEGRATED/, `## #${issueNumber} · Attempt \`${attempt}\` — POST-INTEGRATION VERIFIED`).replace(/<!-- pdfpass2-acceptance:v1[\s\S]*?-->/, encodeRecord(updated));
  await github.updateIssueComment(comment.id, body);
  return { record: updated, run, jobs: applicable };
}

export function errorOutput(error) {
  const code = error instanceof EvidenceError ? error.code : "CONTROLLER_ERROR";
  const digest = createHash("sha256").update(String(error.message)).digest("hex").slice(0, 12);
  return { title: "Acceptance Gate blocked", summary: `${code}: acceptance/integration denied`, text: `Fail-closed diagnostic ${digest}. Inspect the sanitized controller log; no automatic retry.` };
}
