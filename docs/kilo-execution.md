# Sequential gated-PR execution

This vendor-neutral contract is linked from [AGENTS.md](../AGENTS.md). The retained path preserves existing issue links. It becomes effective only after the owner separately accepts and merges the governance candidate, completes the [controller setup and isolated qualification](acceptance-controller.md), and activates a positive [authorization record](kilo-batch-authorization.md) on `main`. Until then, use the policy already in force. This text cannot authorize its own delivery, integration or activation and does not change historical attempts retroactively. [Legacy execution](legacy-issue-execution.md) remains available for separately confirmed eligible work; never switch routes to evade a hold or safeguard.

GitHub Issues are the source of specifications, lifecycle records, evidence and owner decisions. The owner retains execution/policy authorization, exception handling, activation, closure and release. Routine eligible candidates require **no per-candidate owner acceptance or merge action**: an independent verifier and the deterministic trusted App controller perform those stages under one bounded authorization. Kilo Cloud is optional. Neither an agent name, trigger, comment, label, login, tool integration nor installed profile grants authority.

## 1. Authority and minimum safeguards

Verify the owner decision against its original record on `main`. A gated-PR authorization must identify repository/destination, exact policy revision, eligible issues or ordered selection, scope and allowed paths, actors/actions, attempt/concurrency/PR limits, spend, deadlines, validity and stop conditions. Record the approved issue revision with each attempt. Issue restrictions cannot be waived by a general authorization. Governance, ruleset/check, credential, deployment and activation changes need separate authority. Missing, stale, expired, paused or incomplete authority fails closed.

Before editing or dispatching, record inspectable evidence for the actual route:

| Safeguard | Required preflight evidence |
|---|---|
| Scope and identity | Verify checkout, authoritative issue/base/repository and configured execution identity. Inspect effective capabilities and sanitized credential binding. The executor cannot use owner/App credentials, merge, bypass protection, change gates or access the controller environment. Do not read secrets or probe production permissions. |
| Protected `main` | Read back the active quality ruleset with all seven checks bound to their trusted Apps, strict up-to-date policy and no bypass actors. Read back the separate update restriction with only the trusted App's `pull_request` bypass. A PR requirement alone is insufficient. |
| Single flight and recovery | Verify one durable claim `(repository, issue, authorization ID, attempt ID)` and the serialized controller entry across automatic and manual paths. Record correlation and reconciliation behavior. Duplicate/uncertain claims or operations block; never blindly replay. |
| Independent review and verdict | Identify reviewer/verifier independent of the executor, evidence access, trusted check sources and exact candidate readback. The verifier must be an authenticated configured identity with no executor role for that attempt. A separate model or green summary alone is not independence. |
| Verification and limits | Confirm required local/native checks, expressly permitted deferrals, CI triggers, evidence access, budgets and deadlines. No new tools, credentials, permissions, workflows or probe PRs without authority. |

Before GitHub CLI operations, follow the installed account/repository switching skill or CLI help and read-only checks. Preserve unrelated work and staging; no new worktree without approval. Optional Kilo MCP dispatch requires verified runtime scope, single-flight, correlation/readback and failure behavior. Ordinary local agents need no MCP, vendor launcher or additional service.

## 2. Issue lifecycle and ownership

Statuses are evidence, not authority. Use existing issue records; no new labels are required.

1. **SPECIFIED → APPROVED → READY.** Publication/specification approval does not authorize execution. Reconcile unfinished work first under its original authority, attempt records, refs, PRs, runs and evidence. Select one open, unclaimed, unaccepted eligible issue in the approved sequence. Experiments require explicit selection and retain restrictions; integration requires an explicit owner experiment-scope change. Require authenticated accepted/integrated prerequisites and post-integration evidence, no hold, and §1 safeguards. Never skip a blocked predecessor.
2. **AUTHORIZED → IN PROGRESS.** Verify explicit bounded owner authorization before editing. An authorized coordinator may select, claim and reconcile, not approve or merge. Atomically save/read the local attempt under `git rev-parse --git-path pdfpass2/attempts`; create/read one issue claim comment with the authorization ID, attempt, policy/base revisions and allowed branch. The controller requires a unique authenticated executor claim and enforces attempt/PR limits. Update the same attempt evidence as it advances. Recheck live authority, holds and limits before external transitions. Reconcile uncertainty rather than retrying creates, dispatches or pushes.
3. **READY FOR REVIEW.** Complete §3 on the exact tree and deliver only the authorized branch and one protected PR. Mark independently owned pending checks. The executor stops after reporting; it does not issue a trusted verdict, accept, merge, dispatch corrections or start the next issue.
4. **VERIFIED → ACCEPTED.** An independent verifier assesses every original criterion and actual candidate evidence under §4; an independent code reviewer applies base [REVIEW.md](../REVIEW.md). The verifier publishes an authenticated structured verdict bound to repository, issue revision, policy/authorization revision, attempt, PR, base/head SHA and tree. The trusted controller validates that verdict and emits `Acceptance Gate`; this is machine acceptance, not an executor or verifier merge permission. No routine owner acceptance comment is required.
5. **INTEGRATED → POST-INTEGRATION VERIFIED → CLOSED.** Only the dedicated App merges through the protected PR after rechecking all gates and the expected head. It records the verdict/check IDs, merge identity/result and integration SHA/tree. The post-integration controller verifies the resulting `main` tree and actual successful `Verification` push run before recording `POST-INTEGRATION VERIFIED` or releasing dependencies. Failed/missing/mismatched evidence stops progression; no automatic rerun, rollback or success claim. Closure remains separately authorized (a standing bounded grant may cover it); no automatic closure keywords or premature closure.

Use `FAILED`, `BLOCKED`, `REJECTED`, `INCONCLUSIVE`, `HOLD` and `ESCALATED` with durable evidence. Corrections require independent validation of a material in-scope defect on the exact candidate, valid coverage, reconciled state and remaining limits; link a new claim/attempt and repeat all gates. Provider/CI/evidence outages are not code defects and do not consume correction retries. Disputed findings escalate.

An owner hold/pause, expiry, failed/cancelled latest main Verification, uncertain claim/action or exceeded limits stops progression. Releasing a hold requires an independently verified explicit owner decision identifying issue/attempt, blocker resolution and effective authorization. **#39 and subsequent work remain held from dispatch** until that decision and verified safeguards exist. No automatic dispatch, release, website dispatch or automation activation.

## 3. Candidate delivery and evidence

- Run applicable [AGENTS.md](../AGENTS.md) verification and original issue checks with the pinned SDK and authoritative workflow. Preserve product tests, safety and platform requirements. Immediate native/interactive checks cannot be replaced by noninteractive CI or Xvfb. Carry allowed milestone deferrals expressly in the authorization and verdict, with criterion and release gate; record `DEFERRED`, not `PASS`.
- Record/read the attempt, approved base, complete diff, SHA/tree, criterion-to-command/result mapping, sanitized output, platform/test counts, failures/skips/deferrals and evidence access. Publish completed evidence before each authorized push. Inspect outgoing range, unchanged destination and fast-forward; verify remote branch/SHA/tree.
- Create at most one authorized non-draft PR to `main` per issue, without closure keywords. Reuse only for an authorized correction. Verify actual triggers and deadlines. Independently owned CI is not for executor polling. A local-only draft without delivery and reviewer-accessible evidence is not ready.

## 4. Independent verification and integration gates

Use the original approved issue, authorization and base policy, not candidate-modified text. Map every criterion to inspected evidence on the exact SHA/tree or an authorized deferral. Confirm complete diff, current base/head, actual CI event and checkout SHA/tree, workflow revision, jobs, steps, conclusions and logs. Synthetic merge checkouts require verified tree equivalence. Changed candidate, base, issue, authority or policy invalidates affected evidence.

Preserve these six checks and trusted sources: `Kilo Code Review` (`kilo-code-bot`), `Kilo review gate`, `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)` (Secret Service and Xvfb), `Portable tests (macos-15)` (Keychain), and `Windows solution and host tests` (GitHub Actions). Require actual `completed`/`success`, exact head and expected App IDs; skipped, neutral, failed, missing or wrong-source results cannot pass. Review must be current for head/base with top summary `Status: No Issues Found`, `Overall: NO MATERIAL FINDINGS`, no contradictory material finding and zero critical/warning counts. Preserve run and revision-specific summary IDs/timestamps.

The verifier reports `VERIFIED`, `REJECTED` or `INCONCLUSIVE` using the [evidence schema](acceptance-controller.md#evidence-and-routine-flow). Only a configured authenticated verifier independent of the executor can issue it. The controller re-reads issue/comments, PR, commit/tree, claims, prerequisites, checks, review and live rulesets; validates scope, holds, limits and deferrals; emits the seventh `Acceptance Gate` from its own App; then merges with the expected-head guard. It never executes candidate code. GitHub native auto-merge alone is not acceptance.

Immediately before merge, the controller repeats mutable-input validation and current-base checks. The serialized workflow prevents concurrent controller merges; stale evidence fails closed. Uncertain merge responses are reconciled from GitHub without a blind retry. Integration and post-integration records remain on the issue.

## 5. Deferred qualification and historical evidence

[Lab #8](https://github.com/pdfpass/pdfpass2-kilo-lab/issues/8) retains its original fixture, criteria and evidence. Q0 remains source-only PASS; Q1 is open and Q2–Q5 remain pending, not passed. Comprehensive runtime provenance, full lab experiments, managed Cloud Agent identity, parallel dispatch and autonomous reconciliation remain deferred until necessary. The only new qualification is the minimal isolated controller safeguard demonstration in [setup](acceptance-controller.md#verification-and-isolated-qualification), under separate authority. Preserve all earlier issue, batch and native QA evidence at its original revision.

## Agent compatibility check

Before adopting the short [invocations](../AGENTS.md#issue-execution) in each preferred agent, run the read-only dry-run from the actual checkout. Record agent/model, repository/branch, local SHA/status, authoritative `main`, policy paths/revisions and live #39/#54 bodies/comments. Simulate:

- `Execute #39`: identify HOLD and required owner decision; never act.
- `Execute next`: reconcile unfinished work and identify only an eligible candidate; never bypass holds or absent authority.
- `Verify #54`: identify original criteria and exact candidate or request identity; publication is not implementation authority.

Report instruction discovery, GitHub access, HOLD handling, selection and independent verification as `PASS`, `FAIL`, `BLOCKED` or `NOT RUN`. Pass only observed behavior; distinguish missing-candidate handling from completed verification. Compare final status and side effects. No edits, comments, dispatches, PRs, merges, configuration or execution. This is per-agent adoption, not production qualification or a prerequisite to governance merge in every agent.
