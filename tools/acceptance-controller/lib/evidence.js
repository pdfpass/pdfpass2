const PREFIX = "<!-- pdfpass2-acceptance:v1\n";
const SUFFIX = "\n-->";
const REQUIRED_RECORD_FIELDS = [
  "schema", "kind", "repository", "issue", "issueUpdatedAt", "policySha",
  "authorizationId", "authorizationUpdatedAt", "attempt", "pr", "baseSha",
  "headSha", "tree", "actor", "issuedAt", "expiresAt"
];

export class EvidenceError extends Error {
  constructor(code, message) {
    super(message);
    this.name = "EvidenceError";
    this.code = code;
  }
}

export function fail(code, message) {
  throw new EvidenceError(code, message);
}

export function assert(condition, code, message) {
  if (!condition) fail(code, message);
}

export function isSha(value) {
  return typeof value === "string" && /^[0-9a-f]{40}$/.test(value);
}

export function isTimestamp(value) {
  return typeof value === "string" && /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,3})?Z$/.test(value) && Number.isFinite(Date.parse(value));
}

export function stableStringify(value) {
  if (Array.isArray(value)) return `[${value.map(stableStringify).join(",")}]`;
  if (value && typeof value === "object") {
    return `{${Object.keys(value).sort().map((key) => `${JSON.stringify(key)}:${stableStringify(value[key])}`).join(",")}}`;
  }
  return JSON.stringify(value);
}

export function encodeRecord(record) {
  return `${PREFIX}${stableStringify(record)}${SUFFIX}`;
}

export function decodeRecord(body) {
  if (typeof body !== "string") return null;
  const start = body.indexOf(PREFIX);
  if (start < 0) return null;
  const end = body.indexOf(SUFFIX, start + PREFIX.length);
  if (end < 0) fail("MALFORMED_EVIDENCE", "Unterminated acceptance evidence marker");
  let record;
  try {
    record = JSON.parse(body.slice(start + PREFIX.length, end));
  } catch {
    fail("MALFORMED_EVIDENCE", "Invalid acceptance evidence JSON");
  }
  assert(record && typeof record === "object" && !Array.isArray(record), "MALFORMED_EVIDENCE", "Evidence must be a JSON object");
  return record;
}

export function validateCommonRecord(record, kind, expected, { candidateBound = true, attemptBound = true } = {}) {
  assert(record?.schema === 1 && record.kind === kind, "WRONG_RECORD_KIND", `Expected ${kind} evidence`);
  const optionalFields = new Set([
    ...(!candidateBound ? ["pr", "baseSha", "headSha", "tree"] : []),
    ...(!attemptBound ? ["attempt"] : [])
  ]);
  for (const field of REQUIRED_RECORD_FIELDS) assert(optionalFields.has(field) || Object.hasOwn(record, field), "INCOMPLETE_EVIDENCE", `Missing ${field}`);
  assert(record.repository === expected.repository && record.issue === expected.issue, "WRONG_REPOSITORY_OR_ISSUE", "Evidence repository/issue mismatch");
  assert(record.issueUpdatedAt === expected.issueUpdatedAt, "STALE_ISSUE", "Issue specification changed after evidence was issued");
  assert(record.policySha === expected.policySha, "STALE_POLICY", "Policy revision mismatch");
  assert(record.authorizationId === expected.authorizationId && record.authorizationUpdatedAt === expected.authorizationUpdatedAt, "STALE_AUTHORITY", "Authorization revision mismatch");
  if (attemptBound) assert(record.attempt === expected.attempt, "WRONG_ATTEMPT_OR_PR", "Attempt mismatch");
  if (candidateBound) {
    assert(record.pr === expected.pr, "WRONG_ATTEMPT_OR_PR", "PR mismatch");
    assert(record.baseSha === expected.baseSha && record.headSha === expected.headSha && record.tree === expected.tree, "STALE_REVISION", "Base, head or tree mismatch");
    assert(isSha(record.baseSha) && isSha(record.headSha) && isSha(record.tree), "INVALID_REVISION", "Evidence contains an invalid Git object ID");
  }
  assert(isTimestamp(record.issuedAt) && isTimestamp(record.expiresAt), "INVALID_TIME", "Evidence timestamps are invalid");
  assert(Date.parse(record.issuedAt) <= expected.now && expected.now < Date.parse(record.expiresAt), "EXPIRED_EVIDENCE", "Evidence is not currently valid");
  assert(typeof record.actor === "string" && record.actor.length > 0, "MISSING_ACTOR", "Evidence actor is required");
}

export function validateAuthorization(record, expected, config) {
  validateCommonRecord(record, "authorization", expected, { candidateBound: false, attemptBound: false });
  assert(expected.ownerLogins.includes(record.actor), "UNTRUSTED_AUTHORITY", "Authorization was not issued by an owner");
  assert(record.destination === "main" && record.policySha === config.policySha, "WRONG_DESTINATION_OR_POLICY", "Authorization destination/policy mismatch");
  assert(Array.isArray(record.eligibleIssues) && record.eligibleIssues.includes(expected.issue), "WRONG_SCOPE", "Issue is outside authorized scope");
  assert(Array.isArray(record.allowedPaths) && record.allowedPaths.length > 0, "WRONG_SCOPE", "Authorization has no allowed paths");
  assert(record.allowedPaths.every((path) => typeof path === "string" && path.length > 0 && !path.startsWith("/") && !path.includes("..")), "WRONG_SCOPE", "Authorization contains an unsafe path");
  assert(Number.isInteger(record.maxAttempts) && record.maxAttempts > 0, "EXHAUSTED_LIMIT", "Attempt limit is invalid");
  assert(Number.isInteger(record.maxPrs) && record.maxPrs >= 1, "EXHAUSTED_LIMIT", "PR limit is invalid");
  assert(Array.isArray(record.executorLogins) && record.executorLogins.includes(expected.executorLogin), "UNTRUSTED_EXECUTOR", "Executor is outside authorization");
  assert(!record.executorLogins.includes(config.appLogin), "PRIVILEGED_EXECUTOR", "Controller identity cannot be an executor");
  assert(record.experiment === expected.experiment, "EXPERIMENT_SCOPE", "Experiment scope mismatch");
  if (expected.experiment) assert(record.allowExperimentIntegration === true, "EXPERIMENT_SCOPE", "Experiment integration was not explicitly authorized");
  assert(Array.isArray(record.prerequisites), "ABSENT_PREREQUISITE", "Prerequisites are missing");
  assert(record.prerequisites.length >= (config.requiredPrerequisites || 0), "ABSENT_PREREQUISITE", "Required prerequisite evidence is absent");
  assert(record.prerequisites.every((item) => Number.isInteger(item.issue) && isSha(item.integrationSha) && isSha(item.tree) && item.postIntegrationRunId > 0 && item.postIntegrationConclusion === "success"), "ABSENT_PREREQUISITE", "Prerequisite evidence is incomplete");
  assert(Array.isArray(record.deferrals), "UNAUTHORIZED_DEFERRAL", "Deferral list is missing");
  const allowedDeferrals = new Set((config.allowedDeferrals || []).map((item) => item.id));
  assert(record.deferrals.every((item) => typeof item.id === "string" && allowedDeferrals.has(item.id) && typeof item.criterion === "string" && item.criterion && typeof item.releaseGate === "string" && item.releaseGate), "UNAUTHORIZED_DEFERRAL", "Authorization contains an unauthorized or incomplete deferral");
  assert(record.hold === false && record.pause === false, "HOLD", "Authorization is held or paused");
  assert(record.allowIntegration === true && record.allowPostIntegration === true, "MISSING_AUTHORITY", "Integration/post-integration authority is absent");
  assert(record.allowClosure !== true || expected.allowClosure === true, "PREMATURE_CLOSURE", "Closure was not authorized for this operation");
  assert(record.closureState !== "CLOSED" || expected.allowClosure === true, "PREMATURE_CLOSURE", "Controller cannot close an issue during integration");
}

export function validateVerdict(record, expected, authorization, config) {
  validateCommonRecord(record, "verdict", expected);
  assert(expected.verifierLogins.includes(record.actor), "UNTRUSTED_VERIFIER", "Verifier is not authenticated as an authorized independent verifier");
  assert(!authorization.executorLogins.includes(record.actor) && record.actor !== expected.executorLogin, "SELF_ISSUED_VERDICT", "Executor cannot issue the independent verdict");
  assert(record.actor !== config.appLogin, "SELF_ISSUED_VERDICT", "Controller cannot issue its own verdict");
  assert(record.verdict === "VERIFIED", "NOT_VERIFIED", "Independent verdict is not VERIFIED");
  assert(record.executorLogin === expected.executorLogin, "ROLE_SEPARATION", "Verdict executor identity mismatch");
  assert(Number.isInteger(record.prOrdinal) && record.prOrdinal >= 1 && record.prOrdinal <= authorization.maxPrs, "EXHAUSTED_LIMIT", "PR limit exhausted");
  assert(Array.isArray(record.criteria) && record.criteria.length === expected.criteria.length, "INCOMPLETE_CRITERIA", "Criterion count mismatch");
  const expectedCriteria = new Map(expected.criteria.map((item) => [item.id, item.text]));
  const seen = new Set();
  for (const criterion of record.criteria) {
    assert(typeof criterion.id === "string" && expectedCriteria.get(criterion.id) === criterion.text, "INCOMPLETE_CRITERIA", "Criterion identity/text mismatch");
    assert(!seen.has(criterion.id), "INCOMPLETE_CRITERIA", "Duplicate criterion");
    seen.add(criterion.id);
    assert(criterion.result === "PASS" || criterion.result === "DEFERRED", "INCOMPLETE_CRITERIA", "Criterion is not satisfied");
    if (criterion.result === "DEFERRED") {
      assert(authorization.deferrals.some((item) => item.criterion === criterion.id), "UNAUTHORIZED_DEFERRAL", "Criterion deferral is not authorized");
    } else {
      assert(Array.isArray(criterion.evidence) && criterion.evidence.length > 0 && criterion.evidence.every((item) => typeof item === "string" && item.length > 0), "INCOMPLETE_CRITERIA", "Passing criterion has no evidence");
    }
  }
  assert(Array.isArray(record.reviewEvidence) && record.reviewEvidence.length > 0, "MISSING_REVIEW", "Independent review evidence is absent");
  assert(record.reviewEvidence.every((item) => item.checkRunId > 0 && item.conclusion === "success" && item.summaryCommentId > 0 && isTimestamp(item.summaryUpdatedAt)), "MISSING_REVIEW", "Review evidence is incomplete");
  assert(Array.isArray(record.requiredChecks) && record.requiredChecks.length === config.requiredChecks.length, "MISSING_CHECKS", "Required check evidence count mismatch");
  const configured = new Map(config.requiredChecks.map((item) => [item.name, item.appId]));
  const checkNames = new Set();
  for (const check of record.requiredChecks) {
    assert(configured.get(check.name) === check.appId && !checkNames.has(check.name), "WRONG_CHECK_SOURCE", "Required check name/source mismatch");
    checkNames.add(check.name);
    assert(check.checkRunId > 0 && check.conclusion === "success", "FAILED_CHECK", "Required check did not succeed");
  }
  assert(record.nativeQa?.every((item) => item.result === "PASS" || authorization.deferrals.some((deferral) => deferral.id === item.id)), "UNAUTHORIZED_DEFERRAL", "Native QA evidence contains an unauthorized deferral");
}

export function pathAllowed(path, patterns) {
  return patterns.some((pattern) => {
    if (pattern.endsWith("/**")) return path.startsWith(pattern.slice(0, -2));
    return path === pattern;
  });
}
