import { readFileSync } from "node:fs";
import { execFileSync } from "node:child_process";
import { pathToFileURL } from "node:url";
import { GitHubClient } from "./lib/github.js";
import { processIssue } from "./lib/controller.js";
import { decodeRecord, Denial, insist, sha, validateGrant, records } from "./lib/evidence.js";

const root = "tools/acceptance-controller";
export function trusted(
  c,
  doc,
  env,
  git = (args) => execFileSync("git", args, { stdio: "pipe" }).toString().trim(),
) {
  insist(
    env.GITHUB_REF === "refs/heads/main" &&
      env.GITHUB_REPOSITORY === c.repository &&
      sha(c.policySha) &&
      git(["rev-parse", "HEAD"]) === env.GITHUB_SHA,
    "unexpected trusted checkout",
  );
  git(["merge-base", "--is-ancestor", c.policySha, "HEAD"]);
  git([
    "diff",
    "--quiet",
    c.policySha,
    "HEAD",
    "--",
    "AGENTS.md",
    "REVIEW.md",
    "docs/kilo-execution.md",
    "docs/acceptance-controller.md",
    ".github/workflows",
    root,
    `:(exclude)${root}/config.json`,
  ]);
  insist(!/Transition record — NOT AUTHORIZED/.test(doc), "inactive protected authorization");
  const g = decodeRecord(doc);
  validateGrant(g, c, Date.now());
  insist(
    Number.isSafeInteger(c.appId) &&
      c.appId > 0 &&
      c.appLogin === `${c.appSlug}[bot]` &&
      c.verifierLogins.length &&
      !c.verifierLogins.includes(c.appLogin),
    "invalid identity configuration",
  );
  const rulesets = JSON.parse(env.PDFPASS2_ACCEPTANCE_RULESET_PINS);
  for (const pin of [rulesets.quality, rulesets.update])
    insist(
      [pin.id, pin.version].every((n) => Number.isSafeInteger(n) && n > 0),
      "missing administrator ruleset attestation",
    );
  insist(rulesets.quality.id !== rulesets.update.id, "rulesets must be separate");
  return { c: { ...c, rulesets, runtimeSha: env.GITHUB_SHA }, g };
}
export async function dispatch(ctx, event, name) {
  const { c, g, api } = ctx;
  if (name === "workflow_dispatch") return processIssue(ctx, Number(event.inputs.issue), { manual: true });
  if (name === "issue_comment") {
    const comment = event.comment;
    if (
      event.issue.pull_request ||
      event.action !== "created" ||
      !c.verifierLogins.includes(comment.user.login)
    )
      return;
    const v = decodeRecord(comment.body);
    if (v?.kind !== "verdict" || v.verdict !== "VERIFIED") return;
    insist(
      comment.user.login === v.actor && event.issue.number === v.issue && c.repository === v.repository,
      "invalid verdict trigger",
    );
    return processIssue(ctx, v.issue, { verdictId: comment.id });
  }
  const run = event.workflow_run;
  insist(
    name === "workflow_run" &&
      event.action === "completed" &&
      run.event === "push" &&
      run.head_branch === "main" &&
      run.name === "Verification" &&
      run.head_repository.full_name === c.repository,
    "invalid workflow event",
  );
  for (const slot of g.slots) {
    const entries = records(await api.comments(slot.issue), [c.appLogin], "integration");
    if (entries.some(({ r }) => r.mergeSha === run.head_sha && r.state === "INTEGRATED"))
      return processIssue(ctx, slot.issue, { postRun: run });
  }
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const read = (p) => readFileSync(p, "utf8");
    const { c, g } = trusted(
      JSON.parse(read(`${root}/config.json`)),
      read("docs/kilo-batch-authorization.md"),
      process.env,
    );
    if (!process.argv.includes("--preflight")) {
      insist(
        c.appSlug === process.env.ACCEPTANCE_APP_SLUG &&
          String(c.installationId) === process.env.ACCEPTANCE_INSTALLATION &&
          process.env.ACCEPTANCE_APP_TOKEN,
        "wrong minted installation",
      );
      const result = await dispatch(
        { c, g, api: new GitHubClient(process.env.ACCEPTANCE_APP_TOKEN, c.repository), clock: Date.now },
        JSON.parse(read(process.env.GITHUB_EVENT_PATH)),
        process.env.GITHUB_EVENT_NAME,
      );
      console.log(result?.state || "No applicable operation");
    }
  } catch (error) {
    if (error instanceof Denial) console.error(error.message);
    console.error(
      "Acceptance controller stopped. Inspect protected evidence, PR, gate, intent and current main before recovery.",
    );
    process.exitCode = 1;
  }
}
