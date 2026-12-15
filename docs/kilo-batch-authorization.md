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
  - **Prerequisite Baseline**: `#38` was integrated on `main` at `8c435aa6e4ecc250b2aef7aa5d7385aafed7d923` (candidate `18810a595b7bd852acad8359c825fcca0c4622c6`) with its acceptance prerequisite recorded on `#38` prior to this prospective authorization record. This record does not retroactively re-evaluate `#38` or earlier submissions.
  - **Selection Rule**: Select only the single lowest-numbered uncompleted issue `#N` in `#39`–`#44` after `#(N-1)` has both a merged PR on `main` and a recorded owner acceptance or `POST-INTEGRATION VERIFIED` record, with green `main` push `Verification` CI.
- **Excluded Scope**: All experiments (`#28`–`#30`, `#45`), prior issues `<= #38` and future issues `>= #46`, governance/review/workflow files (`AGENTS.md`, `REVIEW.md`, `docs/*execution*.md`, `docs/kilo-batch-authorization.md`, `.github/**`), releases, tags, and website dispatch.

## Permitted Actions & Role Boundaries (`Option B` — Owner Acceptance & Merge)

- **Execution (`Developer`)**:
  - Create one short-lived branch `feat-<N>-<slug>` from `origin/main` after persisting local attempt metadata (`git rev-parse --git-path pdfpass2/attempts`) and confirming a single `IN PROGRESS` claim comment on `#N`.
  - Pass all `AGENTS.md`-required pre-push checks, update the single attempt comment with sanitized evidence and candidate SHA/tree before pushing, and open at most one non-draft PR to `main` (`Refs #<N>`, no auto-close keywords, no commit attribution trailers/footers).
- **Correction (`Remediation`)**:
  - Maximum **1** corrective attempt per issue (`max_remediations_per_issue: 1`), permitted **only** for an independently validated in-scope build/test failure or blocking/warning `kilo-code-bot[bot]` finding on the current candidate SHA. Never consume retry budget on transient runner/provider outages.
- **Verification, Review & Advisory Readiness Pre-Audit (`docs/kilo-execution.md` §4 Option B)**:
  - Require all 6 enforced `main` ruleset status checks concluding `success` on the exact candidate SHA: `Kilo Code Review`, `Kilo review gate`, `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)` (including Linux Secret Service + Xvfb Avalonia launch/close), `Portable tests (macos-15)` (including Keychain), and `Windows solution and host tests`.
  - Require current top-section `kilo-code-bot[bot]` PR summary referencing candidate short SHA with `Status: No Issues Found`, `Overall: NO MATERIAL FINDINGS`, `CRITICAL: 0`, `WARNING: 0`, and no `Address before merge`.
  - Once those 6 checks and review pass, the reconciler publishes a read-only `READY FOR OWNER MERGE` **advisory pre-audit** on `#N` mapping every original `#N` criterion to its candidate test/CI evidence or `AGENTS.md`-permitted deferral. Because Kilo Cloud shares a single GitHub identity, that reconciler pre-audit is advisory only (not executor self-verification or self-acceptance); **the repository owner (`pdfpass`) independently verifies and confirms per-criterion evidence/deferral coverage under §4(4) and §6 before accepting and merging on GitHub**.
  - **OS-shell deferral boundary**: Only genuinely OS-shell-specific interactive checks permitted by `AGENTS.md` (Windows Sandbox E2E, Explorer selection/drag-and-drop, associated PDF viewer, WinForms GUI, macOS Finder) may be deferred to milestone/pre-release QA. Any issue criterion modifying installer/shell registration (`pdfpass2-inno.iss` / `cmds/*.cmd`) or explicitly requiring immediate native/interactive verification must stop with `JOB BLOCKED: BLOCKED`.
- **Acceptance, Integration & Closure (`Forbidden to Agents`)**:
  - `self_acceptance`: **FORBIDDEN** (owner accepts)
  - `self_merge` (`PUT .../pulls/.../merge`): **FORBIDDEN** (owner merges on GitHub after verifying §4(4) & §6)
  - `workflow_rerun_api`: **FORBIDDEN**
  - `issue_closure` / `branch_deletion` / `force_push`: **FORBIDDEN**
  - **Post-integration reconciliation (§6)**: After the owner accepts/merges a `READY FOR OWNER MERGE` (or explicitly owner-accepted) candidate SHA to `main` and `main` push `Verification` CI succeeds, the reconciler records `POST-INTEGRATION VERIFIED` on `#N` (recording actual merged `main` SHA/tree and post-merge CI run URL) before advancing to `#(N+1)`.

## Exact Limits, Spend & Pause Conditions

- **Concurrency Limit**: At most `1` open batch PR targeting `main` at any time.
- **Attempt Ceiling**: At most `1` initial attempt + `1` corrective remediation attempt (`2` candidate pushes total) per eligible issue; exhaustion immediately posts `ESCALATED` and halts progression.
- **Per-Candidate Gate Wait Deadline**: `60 minutes` per pushed candidate SHA for CI/review completion before escalating as a non-defect provider/CI timeout.
- **Spend Ceiling**: Bounded by active Kilo Cloud workspace credit allowance and at most `12` total coding/remediation pushes across `#39`–`#44`.
- **Immediate Pause Conditions** (any one halts dispatch, remediation, and readiness audits with `NOOP` / `BLOCKED`):
  1. `Status` in this file is not `ACTIVE` (e.g., `PAUSED`, `COMPLETED`, `REVOKED`).
  2. Current UTC timestamp is outside `Valid Interval`.
  3. Any open issue in `pdfpass/pdfpass2` authored by `pdfpass` is titled `KILO-BATCH-PAUSE` (instant owner emergency brake without a git commit).
  4. Latest `Verification` push run on `main` is failing or cancelled.
  5. Current sequence issue has an unresolved `ESCALATED` or `BLOCKED` record, or `> 1` open PR / unexpected draft PR targets `main`.
