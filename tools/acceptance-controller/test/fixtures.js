import { encodeRecord } from "../lib/evidence.js";

export const NOW = Date.parse("2026-12-17T02:00:00Z");
export const BASE = "a".repeat(40);
export const HEAD = "b".repeat(40);
export const TREE = "c".repeat(40);
export const MERGE = "d".repeat(40);
export const POLICY = "e".repeat(40);
export const PREREQUISITE = "f".repeat(40);

export const config = {
  repository: "pdfpass/pdfpass2", policySha: POLICY, appId: 999,
  appSlug: "pdfpass2-acceptance", appLogin: "pdfpass2-acceptance[bot]",
  ownerLogins: ["pdfpass"], verifierLogins: ["independent-verifier"],
  qualityRulesetName: "PDFPass2 main quality", updateRulesetName: "PDFPass2 main integration only",
  requiredChecks: [
    { name: "Kilo Code Review", appId: 2193792 },
    { name: "Kilo review gate", appId: 15368 },
    { name: "Portable tests (windows-2025)", appId: 15368 },
    { name: "Portable tests (ubuntu-24.04)", appId: 15368 },
    { name: "Portable tests (macos-15)", appId: 15368 },
    { name: "Windows solution and host tests", appId: 15368 }
  ],
  allowedDeferrals: [{ id: "native-milestone" }], requiredPrerequisites: 1
};

export function authorization(overrides = {}) {
  return {
    schema: 1, kind: "authorization", repository: config.repository, issue: 56,
    issueUpdatedAt: "2026-12-17T01:00:00Z", policySha: POLICY,
    authorizationId: "GOV-56-001", authorizationUpdatedAt: "2026-12-17T01:10:00Z",
    attempt: "56-test", pr: 57, baseSha: BASE, headSha: HEAD, tree: TREE,
    actor: "pdfpass", issuedAt: "2026-12-17T01:20:00Z", expiresAt: "2026-12-17T03:00:00Z",
    destination: "main", eligibleIssues: [56], allowedPaths: ["docs/**", "tools/acceptance-controller/**"],
    maxAttempts: 1, maxPrs: 1,
    executorLogins: ["coding-agent"], experiment: false,
    prerequisites: [{ issue: 54, integrationSha: PREREQUISITE, tree: PREREQUISITE, postIntegrationRunId: 123, postIntegrationConclusion: "success" }],
    deferrals: [], hold: false, pause: false, allowIntegration: true,
    allowPostIntegration: true, allowClosure: false, closureState: "OPEN", ...overrides
  };
}

export function verdict(overrides = {}) {
  return {
    schema: 1, kind: "verdict", repository: config.repository, issue: 56,
    issueUpdatedAt: "2026-12-17T01:00:00Z", policySha: POLICY,
    authorizationId: "GOV-56-001", authorizationUpdatedAt: "2026-12-17T01:10:00Z",
    attempt: "56-test", pr: 57, baseSha: BASE, headSha: HEAD, tree: TREE,
    actor: "independent-verifier", issuedAt: "2026-12-17T01:30:00Z", expiresAt: "2026-12-17T02:30:00Z",
    verdict: "VERIFIED", executorLogin: "coding-agent",
    criteria: [{ id: "D1", text: "Controller works", result: "PASS", evidence: ["issuecomment:1"] }],
    reviewEvidence: [{ checkRunId: 101, conclusion: "success", summaryCommentId: 3, summaryUpdatedAt: "2026-12-17T01:29:00Z" }],
    requiredChecks: config.requiredChecks.map((item, index) => ({ ...item, checkRunId: 101 + index, headSha: HEAD, conclusion: "success" })),
    nativeQa: [], prOrdinal: 1, ...overrides
  };
}

export function integrationRecord(overrides = {}) {
  return {
    schema: 1, kind: "integration", repository: config.repository, issue: 56,
    issueUpdatedAt: "2026-12-17T01:00:00Z", policySha: POLICY,
    authorizationId: "GOV-56-001", authorizationUpdatedAt: "2026-12-17T01:10:00Z",
    attempt: "56-test", pr: 57, baseSha: BASE, headSha: HEAD, tree: TREE,
    actor: config.appLogin, issuedAt: "2026-12-17T01:40:00Z", expiresAt: "2026-12-18T01:40:00Z",
    verdictCommentId: 2, acceptanceCheckRunId: 9999, mergeActor: config.appLogin,
    mergeCommitSha: MERGE, integrationTree: TREE,
    postIntegration: { state: "PENDING", workflow: "verification.yml", event: "push" }, ...overrides
  };
}

function comment(id, login, record, updatedAt = "2026-12-17T01:30:00Z") {
  return { id, user: { login }, body: `Evidence\n${encodeRecord(record)}`, updated_at: updatedAt };
}

export class FakeGitHub {
  constructor() {
    this.repository = config.repository;
    this.issueData = {
      number: 56, state: "open", updated_at: "2026-12-17T01:00:00Z", labels: [],
      body: "## Done when\n\n- [ ] Controller works\n"
    };
    this.pullData = {
      number: 57, state: "open", draft: false, merged: false,
      base: { ref: "main", sha: BASE }, head: { sha: HEAD, repo: { full_name: config.repository } }
    };
    this.comments = [
      comment(1, "pdfpass", authorization()),
      comment(2, "independent-verifier", verdict()),
      { id: 30, user: { login: "coding-agent" }, updated_at: "2026-12-17T01:25:00Z", body: encodeRecord({ kind: "claim", authorizationId: "GOV-56-001", attempt: "56-test", pr: 57, headSha: HEAD }) },
      { id: 3, user: { login: "kilo-code-bot[bot]" }, updated_at: "2026-12-17T01:29:00Z", body: `**Status:** No Issues Found\n**Candidate:** ${HEAD}\n**Overall:** NO MATERIAL FINDINGS\nCRITICAL: 0, WARNING: 0` }
    ];
    this.files = [{ filename: "docs/kilo-execution.md" }];
    this.runs = config.requiredChecks.map((item, index) => ({ id: 101 + index, name: item.name, app: { id: item.appId }, head_sha: HEAD, status: "completed", conclusion: "success" }));
    this.quality = {
      id: 1, name: config.qualityRulesetName, enforcement: "active",
      conditions: { ref_name: { include: ["~DEFAULT_BRANCH"] } }, bypass_actors: [],
      rules: [
        { type: "deletion" }, { type: "non_fast_forward" }, { type: "pull_request" },
        { type: "required_status_checks", parameters: { strict_required_status_checks_policy: true, required_status_checks: [...config.requiredChecks, { name: "Acceptance Gate", appId: config.appId }].map((item) => ({ context: item.name, integration_id: item.appId })) } }
      ]
    };
    this.update = {
      id: 2, name: config.updateRulesetName, enforcement: "active",
      conditions: { ref_name: { include: ["~DEFAULT_BRANCH"] } },
      rules: [{ type: "update" }],
      bypass_actors: [{ actor_id: config.appId, actor_type: "Integration", bypass_mode: "pull_request" }]
    };
    this.mainSha = BASE;
    this.mergeResult = { merged: true, sha: MERGE };
    this.mergeError = null;
    this.createdChecks = [];
    this.updatedChecks = [];
    this.createdComments = [];
    this.updatedComments = [];
    this.mergeCalls = 0;
    this.verificationRun = { id: 456, name: "Verification", event: "push", head_sha: MERGE, status: "completed", conclusion: "success", updated_at: "2026-12-17T02:10:00Z" };
    this.verificationJobs = ["Portable tests (windows-2025)", "Portable tests (ubuntu-24.04)", "Portable tests (macos-15)", "Windows solution and host tests"].map((name) => ({ name, head_sha: MERGE, conclusion: "success" }));
    this.prerequisiteRecord = { kind: "integration", actor: config.appLogin, mergeCommitSha: PREREQUISITE, tree: PREREQUISITE, postIntegration: { state: "VERIFIED", runId: 123, conclusion: "success" } };
  }

  repoPath(suffix) { return `/repos/${this.repository}${suffix}`; }
  async issue(number) { return number === 56 ? structuredClone(this.issueData) : { number, state: "closed" }; }
  async issueComments(number) {
    if (number === 56) return structuredClone(this.comments);
    return [{ id: 900, user: { login: config.appLogin }, body: encodeRecord(this.prerequisiteRecord) }];
  }
  async pull() {
    if (this.reconcileMerged && this.mergeCalls > 0) return { ...structuredClone(this.pullData), merged: true, merge_commit_sha: MERGE };
    return structuredClone(this.pullData);
  }
  async app() { return { id: config.appId, slug: config.appSlug }; }
  async commit(sha) {
    if (sha === HEAD || sha === MERGE) return { sha, commit: { tree: { sha: TREE } } };
    throw new Error(`Unknown commit ${sha}`);
  }
  async ref(name) { return { object: { sha: name === "main" ? this.mainSha : HEAD } }; }
  async pullFiles() { return structuredClone(this.files); }
  async checkRuns() { return structuredClone(this.runs); }
  async rulesets() { return [{ id: 1 }, { id: 2 }]; }
  async ruleset(id) { return structuredClone(id === 1 ? this.quality : this.update); }
  async createCheck(input) {
    const check = { id: 9999, ...input };
    this.createdChecks.push(check);
    return check;
  }
  async updateCheck(id, input) { this.updatedChecks.push({ id, ...input }); }
  async createIssueComment(issue, body) {
    const created = { id: 4, issue, body, user: { login: config.appLogin }, updated_at: "2026-12-17T02:00:00Z" };
    this.createdComments.push(created);
    this.comments.push(created);
    return created;
  }
  async updateIssueComment(id, body) { this.updatedComments.push({ id, body }); }
  async merge(pr, sha) {
    this.mergeCalls++;
    if (this.mergeError) throw this.mergeError;
    return this.mergeResult;
  }
  async workflowRuns() { return { workflow_runs: this.verificationRun ? [this.verificationRun] : [] }; }
  async request(path) {
    if (path === `/repos/${config.repository}/actions/runs/456/jobs?per_page=100`) return { jobs: structuredClone(this.verificationJobs) };
    throw new Error(`Unexpected request ${path}`);
  }
}

export function validationInput(github, overrides = {}) {
  return { github, config, issueNumber: 56, prNumber: 57, attempt: "56-test", executorLogin: "coding-agent", now: NOW, ...overrides };
}
