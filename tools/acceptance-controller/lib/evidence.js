import { createHash } from "node:crypto";

// Only controller-authored diagnostics may cross the credentialed log boundary.
export class Denial extends Error {}
export function insist(ok, reason) {
  if (!ok) throw new Denial(reason);
}
export const sha = (s) => typeof s === "string" && /^[0-9a-f]{40}$/.test(s);
const canonical = (value) =>
  JSON.stringify(value, (_, v) =>
    v && typeof v === "object" && !Array.isArray(v)
      ? Object.fromEntries(
          Object.keys(v)
            .sort()
            .map((k) => [k, v[k]]),
        )
      : v,
  );
export const digest = (value) => createHash("sha256").update(canonical(value)).digest("hex");
export const issueRevision = (i) => digest([i.number, i.title, i.body, i.labels.map((l) => l.name).sort()]);
export const encodeRecord = (value) => `<!-- pdfpass2-acceptance:v1\n${JSON.stringify(value)}\n-->`;
export function decodeRecord(body) {
  const marker = "<!-- pdfpass2-acceptance:v1";
  if (!body.includes(marker)) return null;
  const parts = body.split(marker);
  insist(parts.length === 2 && parts[1].includes("\n-->"), "ambiguous or incomplete evidence");
  const value = JSON.parse(parts[1].split("\n-->")[0]);
  insist(value?.schema === 1 && typeof value.kind === "string", "invalid evidence schema");
  return value;
}
export function records(comments, logins, kind) {
  return comments
    .filter((c) => logins.includes(c.user.login))
    .flatMap((comment) => {
      const r = decodeRecord(comment.body);
      if (r?.kind !== kind) return [];
      insist(r.actor === comment.user.login, "record author mismatch");
      return [{ comment, r }];
    });
}
export function one(list, reason) {
  insist(list.length === 1, reason);
  return list[0];
}
export function criteria(body) {
  const sections = [
    ...body.replace(/\r\n/g, "\n").matchAll(/^## Done when[ \t]*\n([\s\S]*?)(?=^## |(?![\s\S]))/gim),
  ];
  const section = one(sections, "expected one Done when section")[1].trim();
  const parts = section.split(/^- \[[ xX]\] /gm);
  insist(parts.shift() === "" && parts.length && parts.every((p) => p.trim()), "unsupported criteria layout");
  return parts.map((p, i) => ({ id: `D${i + 1}`, text: p.trim() }));
}
export const pathAllowed = (path, patterns) =>
  typeof path === "string" &&
  patterns.some((p) => (p.endsWith("/**") ? path.startsWith(p.slice(0, -2)) : p === path));
export const same = (a, b) => canonical(a) === canonical(b);
export const proof = (a) =>
  Array.isArray(a) && a.length > 0 && a.every((s) => typeof s === "string" && s.trim());
export function current(record, now) {
  insist(
    [record.issuedAt, record.expiresAt].every(
      (s) => typeof s === "string" && /^\d{4}-\d\d-\d\dT.*Z$/.test(s),
    ) &&
      Date.parse(record.issuedAt) <= now &&
      now < Date.parse(record.expiresAt),
    "expired or invalid record",
  );
}
export function validateGrant(g, config, now) {
  insist(
    g?.kind === "authorization" &&
      g.schema === 1 &&
      g.active === true &&
      g.hold === false &&
      g.pause === false &&
      typeof g.authorizationId === "string" &&
      /^[\w-]{1,100}$/.test(g.authorizationId),
    "no active named authorization",
  );
  insist(
    g.repository === config.repository &&
      g.destination === "main" &&
      sha(g.policySha) &&
      g.policySha === config.policySha,
    "wrong policy or destination",
  );
  insist(
    config.ownerLogins.includes(g.actor) &&
      g.allowIntegration === true &&
      g.allowPostIntegration === true &&
      g.allowClosure === false,
    "operation not authorized",
  );
  current(g, now);
  insist(
    g.maxConcurrent === 1 &&
      g.externalSpend === 0 &&
      g.maxAttempts === g.slots.length &&
      g.maxPrs === g.slots.length &&
      g.maxCorrections === 0 &&
      g.slots.length > 0,
    "unsupported grant limits",
  );
  for (const key of ["issue", "branch", "attempt"])
    insist(new Set(g.slots.map((s) => s[key])).size === g.slots.length, "duplicate grant slot");
  for (const s of g.slots) {
    insist(
      Number.isSafeInteger(s.issue) &&
        s.issue > 0 &&
        typeof s.attempt === "string" &&
        /^[\w-]+$/.test(s.attempt) &&
        typeof s.branch === "string" &&
        /^[\w/-]+$/.test(s.branch) &&
        s.branch !== "main" &&
        /^[0-9a-f]{64}$/.test(s.issueRevision),
      "invalid reserved slot",
    );
    insist(
      typeof s.executor === "string" &&
        s.executor &&
        ![config.appLogin, ...config.ownerLogins, ...config.verifierLogins].includes(s.executor),
      "executor not independent",
    );
    insist(
      s.paths?.length &&
        s.paths.every((p) => typeof p === "string" && !p.includes("..") && !p.startsWith("/")) &&
        Array.isArray(s.nativeQa) &&
        s.nativeQa.every((q) => typeof q.id === "string" && q.id && /^D[1-9]\d*$/.test(q.criterion)) &&
        new Set(s.nativeQa.map((q) => q.id)).size === s.nativeQa.length &&
        Array.isArray(s.prerequisites) &&
        Array.isArray(s.deferrals),
      "incomplete approved scope",
    );
    insist(s.holdReleased === true, "unreleased issue hold");
    if (config.repository === "pdfpass/pdfpass2" && s.issue >= 39)
      insist(
        Number.isSafeInteger(s.releaseComment) && Number.isSafeInteger(s.releaseVerification),
        "missing independent HOLD release evidence",
      );
  }
}
export function binding(record, expected, now) {
  for (const [key, value] of Object.entries(expected)) insist(record[key] === value, `stale ${key}`);
  current(record, now);
}
export function verifyCriteria(verdict, slot, expected) {
  const check = (items, required, native) => {
    insist(Array.isArray(items) && items.length === required.length, "incomplete evidence");
    for (const spec of required) {
      const item = one(
        items.filter((i) => i.id === spec.id),
        "missing or duplicate criterion",
      );
      insist(
        native
          ? item.criterion === spec.criterion && expected.some((c) => c.id === spec.criterion)
          : item.text === spec.text,
        "criterion mismatch",
      );
      if (item.result === "PASS") insist(proof(item.evidence), "empty passing evidence");
      else
        insist(
          item.result === "DEFERRED" &&
            slot.deferrals.some(
              (d) =>
                d.id === item.id &&
                d.criterion === (native ? spec.criterion : spec.id) &&
                d.releaseGate &&
                d.releaseGate === item.releaseGate,
            ),
          "unauthorized deferral",
        );
    }
  };
  check(verdict.criteria, expected, false);
  check(verdict.nativeQa, slot.nativeQa, true);
}
