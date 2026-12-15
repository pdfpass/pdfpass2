# Kilo Batch Authorization Record

Canonical owner-designated batch authorization record under [AGENTS.md](../AGENTS.md) and [Kilo execution](kilo-execution.md). Effective only after the repository owner merges the dedicated governance pull request introducing or updating this file into `main` (this file does not self-authorize its own governance PR, nor apply retroactively to prior submissions). Candidate task branches and pull requests must treat this file as read-only governance policy; any candidate diff modifying this file outside separate owner-authorized governance work is invalid and must block or escalate.

## Active Batch Metadata

- **Authorization ID**: `PROD-BATCH-F-001`
- **Status**: `ACTIVE`
- **Repository**: `pdfpass/pdfpass2` (base/destination branch: `main`; `pdfpass/PDFPass` is read-only)
- **Authorizing Owner**: `pdfpass` (merged to `main` via owner-approved governance PR under `Protect main` ruleset)
- **Valid Interval**: `2026-12-15T12:00:00Z` through `2026-12-18T23:59:59Z`
- **Authoritative Policy Baseline**: `origin/main` as of the owner-merged governance commit introducing or updating this record (at or fast-forward from `main` `d3fbd115791fd8241b0db6bbc29bd6ebdeefb16b`, including `AGENTS.md` `d9418e5682a5b9c037c914a6319765c504c00f17`, `docs/kilo-execution.md` `a38db80f49a35294a2b772029432af94ae63f1b8` plus its pointer to this file, `REVIEW.md` `3d72a7a0ee691a032658b8244c9e05b6d9547dd6`, and `.github/workflows/verification.yml` from PR `#51`).

## Eligible Issues & Selection Rule

- **Prospective Eligible Migration Issues (strict numerical order, one issue at a time)**: `#39, #40, #41, #42, #43, #44`
  - **Separately Established `#38` Baseline for `#39`**: `#38` was integrated on `main` at `8c435aa6e4ecc250b2aef7aa5d7385aafed7d923` (matching accepted candidate `18810a595b7bd852acad8359c825fcca0c4622c6`) with its acceptance prerequisite recorded on `#38` prior to this prospective authorization record. That separately established `#38` baseline satisfies `#39`'s predecessor prerequisite without retroactively re-evaluating `#38` or earlier submissions.
  - **Selection Rule (`#39`–`#44`)**: Select only the single lowest-numbered uncompleted issue `#N` in `#39`–`#44`. Issue `#39` requires the `#38` baseline above plus green `main` push `Verification` CI. Each subsequent issue `#N` (`#40`–`#44`) may be selected **only after** predecessor `#(N-1)` has **all** of: (1) a durable owner acceptance and §4(4) criterion-coverage record on `#(N-1)` for the exact integrated candidate SHA/tree, (2) a merged PR on `main`, and (3) a completed `POST-INTEGRATION VERIFIED` record on `#(N-1)` confirming both candidate-to-merged-`main`-tree consistency and a passing `main` push `Verification` CI run for that integration.
- **Excluded Scope**: All experiments (`#28`–`#30`, `#45`), prior issues `<= #38` and future issues `>= #46`, governance/review/workflow files (`AGENTS.md`, `REVIEW.md`, `docs/*execution*.md`, `docs/kilo-batch-authorization.md`, `.github/**`), releases, tags, and website dispatch.

## Permitted Actions & Role Boundaries (`Option B` — Owner Criterion Record, Acceptance & Merge)

- **Execution (`Developer`)**:
  - **Exclusive durable claim before dispatch (`docs/kilo-execution.md` §§1–2)**: Require single-flight trigger serialization (`skipIfRunning: true`, with no concurrent manual or automated batch dispatch) and persist the durable claim correlation `(pdfpass/pdfpass2, <N>, PROD-BATCH-F-001, <Attempt-ID>)` before dispatch or editing — atomically saving and reading back the local attempt record under `git rev-parse --git-path pdfpass2/attempts` outside tracked files, verifying zero existing `feat-<N>-*` remote refs, PRs, or active claims, and creating/reading back one `IN PROGRESS` comment on `#N` carrying that correlation tuple, then rechecking claims before editing. An issue comment alone is not atomic; if exclusive claim acquisition, durable identity recovery, or dispatch state is uncertain or fails, **block and reconcile immediately** without duplicate action or branch creation.
  - Create one short-lived branch `feat-<N>-<slug>` from `origin/main`, pass all `AGENTS.md`-required pre-push checks, update the single attempt comment with sanitized evidence and candidate SHA/tree **before every push**, and open at most one non-draft PR to `main` (`Refs #<N>`, no auto-close keywords, no commit attribution trailers/footers).
- **Correction (`Remediation`, `docs/kilo-execution.md` §5)**:
  - Maximum **1** corrective attempt per issue (`max_remediations_per_issue: 1`), permitted **only** for an independently validated, **material (`BLOCKING`), in-scope defect** on the current candidate SHA (whether from a required build/test failure or an independently confirmed `BLOCKING` material in-scope review defect per `REVIEW.md`, where severity tags and `BLOCKING`/`NONBLOCKING` materiality are distinct). Nonblocking observations (including nonblocking `warning` or `info` items), out-of-scope findings, disputed findings, and transient provider/CI/evidence outages never authorize or consume a corrective attempt.
- **Verification, Review & Owner §4(4) Criterion Record (`docs/kilo-execution.md` §4 Option B)**:
  - Require all 6 enforced `main` ruleset status checks concluding `success` on the exact candidate SHA: `Kilo Code Review`, `Kilo review gate`, `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)` (including Linux Secret Service + Xvfb Avalonia launch/close), `Portable tests (macos-15)` (including Keychain), and `Windows solution and host tests`.
  - Require current top-section `kilo-code-bot[bot]` PR summary referencing candidate short SHA with `Status: No Issues Found`, `Overall: NO MATERIAL FINDINGS`, `CRITICAL: 0`, `WARNING: 0`, and no `Address before merge`.
  - Once those 6 checks and review pass, the reconciler may publish a read-only `READY FOR OWNER MERGE` **advisory pre-audit** on `#N` summarizing candidate evidence, but because Kilo Cloud shares a single GitHub identity, that pre-audit does **not** satisfy §4(4) or §6.
  - **Mandatory durable owner §4(4) & §6 record before merge**: Before accepting or merging PR `#M`, the repository owner (`pdfpass`, acting as the independent party under §4(4) and §6) must independently inspect and **durably record on `#N`**, for the **exact candidate SHA and tree**: (1) the inspected passing evidence or `AGENTS.md`-permitted deferral for **every** original `#N` criterion (never inferring criterion coverage from summary CI/review status or advisory pre-audit alone, and **blocking acceptance and merge** if any criterion lacks passing evidence or a permitted deferral), and (2) the explicit owner acceptance record citing `PROD-BATCH-F-001`, exact candidate SHA/tree, CI/review evidence URLs, and any accepted policy-consistent deferrals.
  - **OS-shell deferral boundary**: Only genuinely OS-shell-specific interactive checks permitted by `AGENTS.md` (Windows Sandbox E2E, Explorer selection/drag-and-drop, associated PDF viewer, WinForms GUI, macOS Finder) may be deferred to milestone/pre-release QA. Any issue criterion modifying installer/shell registration (`pdfpass2-inno.iss` / `cmds/*.cmd`) or explicitly requiring immediate native/interactive verification must stop with `JOB BLOCKED: BLOCKED`.
- **Acceptance, Integration & Closure (`Forbidden to Agents`)**:
  - `self_acceptance`: **FORBIDDEN** (owner records durable §4(4) + §6 acceptance after rechecking pause/expiry)
  - `self_merge` (`PUT .../pulls/.../merge`): **FORBIDDEN** (owner merges on GitHub only after recording durable §4(4) + §6 acceptance and rechecking pause/expiry)
  - `workflow_rerun_api`: **FORBIDDEN**
  - `issue_closure` / `branch_deletion` / `force_push`: **FORBIDDEN**
  - **Post-integration reconciliation (§6)**: Only after (a) a durable owner §4(4) + §6 acceptance record exists on `#N` for the exact merged candidate SHA/tree, (b) the owner has merged the PR into `main`, (c) the resulting `main` tree is verified consistent with the accepted candidate tree, and (d) the `main` push `Verification` CI run for that merged revision succeeds, the reconciler records `POST-INTEGRATION VERIFIED` on `#N` (with merged `main` SHA/tree and push CI URL) to unlock `#(N+1)`. Merge alone never implies acceptance.

## Exact Limits, Spend & Pause Conditions

- **Concurrency Limit**: At most `1` open batch PR targeting `main` at any time.
- **Attempt Ceiling**: At most `1` initial attempt + `1` corrective remediation attempt (`2` candidate pushes total) per eligible issue; exhaustion immediately posts `ESCALATED` and halts progression.
- **Per-Candidate Gate Wait Deadline**: `60 minutes` per pushed candidate SHA for CI/review completion before escalating as a non-defect provider/CI timeout.
- **Spend Ceiling**: Bounded by active Kilo Cloud workspace credit allowance and at most `12` total coding/remediation pushes across `#39`–`#44`.
- **Immediate Pause & Stop Conditions (`docs/kilo-execution.md` §§6–7)**: Any condition below immediately stops **all** batch activity — including dispatch, new attempts, remediation, readiness pre-audits, **owner acceptance, PR integration/merge**, and post-integration progression (`NOOP` / `BLOCKED`). Both agents (before every action) and the repository owner (**immediately before recording acceptance and immediately before merging any PR**, including one previously marked `READY FOR OWNER MERGE`) must recheck that no pause, expiry, or limit condition holds:
  1. `Status` in this file is not `ACTIVE` (e.g., `PAUSED`, `COMPLETED`, `REVOKED`).
  2. Current UTC timestamp is outside `Valid Interval`.
  3. Any open issue in `pdfpass/pdfpass2` authored by `pdfpass` is titled `KILO-BATCH-PAUSE` (instant owner emergency brake without a git commit).
  4. Latest `Verification` push run on `main` is failing or cancelled.
  5. Current sequence issue has an unresolved `ESCALATED` or `BLOCKED` record, spend/attempt limits are exhausted, or `> 1` open PR / unexpected draft PR targets `main`.
