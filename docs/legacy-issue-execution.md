# Legacy issue execution (historical)

**Inactive.** Use [issue execution](issue-execution.md) for all new manual work. Retained only to interpret historical attempts under their original policy revision.

Execute one issue per implementation request. Read-only analysis, reviews and planning require no implementation confirmation.

## 1. Preflight

- Verify checkout, revision, remote destination, authorized GitHub identity and access. Explicitly target `pdfpass/pdfpass2`.
- Before GitHub CLI operations, discover and follow the installed account/repository switching skill. If absent, use CLI help and read-only checks.
- Resolve routine context mismatches without changing remotes or credentials. Preserve the existing checkout and tool context. Extra worktrees require owner approval.
- Inventory staged, unstaged and untracked changes. Preserve unrelated work and its staging state. Never stash, reset, clean or overwrite it. If isolation is unsafe, report BLOCKED in-session and stop.

## 2. Select

- **Resume first:** Before new selection, reconcile unfinished confirmed attempts with the owner decision, checkout, remote refs, evidence and issue comments. Resume only missing authorized steps under the same ID without reconfirmation; do not rerun delivered work. If authority, state or request conflicts, report BLOCKED. Otherwise select the lowest-numbered eligible migration issue; experiments require explicit selection.
- Read criteria, restrictions, comments and evidence. Check claims, assignments and ongoing work before selection and again before editing. Skip issues in progress. Stop and report BLOCKED on a conflicting claim after confirmation.
- Execution is sequential. Conflict checks do not guarantee exclusivity. If an owner-authorized coordinator is configured, follow its ownership and recovery protocol before editing; block on acquisition failure. Do not provision a coordinator.
- Require an open issue, resolved blockers and recorded owner acceptance of each prerequisite revision. Verify required capabilities before confirmation, including remote native verification.
- Before confirmation, verify local Git metadata storage and the ability to create, edit and read back an issue comment accessible to the reviewer. Use the issue comment for sanitized, publication-safe text evidence (actual command output and native check records, not summaries alone). For required evidence unsuitable for the public repository, including binary artifacts, verify an owner-authorized reviewer-accessible channel. If required evidence cannot be delivered, report BLOCKED in-session.
- Apply the latest applicable direct owner instruction or owner decision recorded through an owner-designated channel. Verify its origin, issue and relevant revision. Account identity, executor reports and reviewer recommendations alone cannot authorize changes or acceptance.
- Exclude accepted work and submissions awaiting acceptance, including integrated changes and reports without status. A later explicit owner request for rework supersedes a prior submission.
- Retry FAILED or BLOCKED attempts only on explicit owner request after blockers clear. If authority is unclear, a required capability is missing, the selected issue is ineligible or no issue qualifies, report BLOCKED in-session before confirmation and stop.

## 3. Authorize and implement

Ask "Start to implement #N?" with the selected number and wait for owner confirmation. An explicit owner instruction to implement rework or retry that issue counts as confirmation.

- Confirmation covers only that issue's implementation, required verification, task-branch commits and pushes, verification-only PR creation and closure under remote native verification, verification report and migration-only fast-forward integration into `main`.
- Immediately after confirmation, atomically save and read back a local attempt record under `git rev-parse --git-path pdfpass2/attempts` (outside tracked files). Record unique ID, issue, confirmation provenance, authorized scope/base/branch, phase, evidence locations and known comment/commit/remote identities; checkpoint before and after irreversible steps. Create and read back one issue comment with the attempt ID and IN PROGRESS marker, then update that same comment through final reporting. The confirmation authorizes this record and comment; neither grants authority. Reuse the ID on resume; owner-authorized retries/rework get new IDs. If identity cannot be saved or recovered, block without duplicate publication.
- Respect issue restrictions. Experiments follow their specified branches and delivery rules. Never integrate them into `main` under this authorization.
- Use short-lived branches prefixed with `feat-`, `fix-`, `content-`, `docs-` or `chore-`, or the specified experimental branch.
- Continue without further routine approvals. Interrupt only for a material blocker or unresolved owner decision.

## 4. Verify

- Before final delivery, run all applicable local, native and pre-delivery acceptance checks. Map each criterion to evidence for the tested commit or recorded source tree.
- Isolate verification from unrelated changes. Compare the tested tree with the delivery candidate. For differences, inspect and record the diff, rerun affected checks and justify retained results. Report BLOCKED if coverage cannot be established.
- **Remote native verification:** For unavailable native platforms, follow [remote native verification](remote-native-verification.md) before confirmation.
- Remote CI is reviewer-owned unless assigned to the executor by the owner, approved issue or remote native verification. Never poll or wait for reviewer-owned CI.

## 5. Deliver

- For executor-owned CI, inspect [verification.yml](../.github/workflows/verification.yml) before confirmation for the authorized trigger and deadline. Block if no trigger is authorized.
- Before each push or integration, publish and read back required sanitized evidence for completed checks or authorized artifact references in the attempt comment. Identify pending authorized remote native checks. Confirm reviewer access; block on failure. Add post-delivery evidence as available.
- Pass pre-delivery checks before pushing, except authorized remote native checks. Inspect the exact candidate diff; commit and push only authorized changes. Omit attribution trailers and generated footers. Pass all pre-integration checks before integrating.
- Before each push or integration, refresh the destination ref (use the authorized base for a new branch). Inspect the entire outgoing commit range and cumulative diff, not just the final commit; every outgoing change must be authorized. Require fast-forward and an unchanged destination at update; block on unrelated changes or divergence. Verify each resulting remote branch, SHA and tree against the verified candidate.
- Verify executor-owned CI against the delivered SHA or matching remote native verification checkout tree.
- Bound waiting by the applicable deadline. If the run cannot be identified, the result is inaccessible or the deadline expires, report BLOCKED with any run reference. If no limit applies, check once and report unresolved executor-owned CI as BLOCKED. Pending reviewer-owned CI never blocks delivery.
- A required CI failure means FAILED. Report the delivered SHA and failure. Do not roll back, rewrite history, make follow-up commits, open PRs or trigger additional workflows without separate authorization.

## 6. Report and stop

- Finalize the single attempt comment with the report, including failed or incomplete work, using the verified persisted ID. Record completion after readback. A finalized FAILED or BLOCKED attempt requires owner-authorized retry for further implementation; resume unfinished handoff without repeating work.
- After interruption or timeout, search all issue comments for the persisted ID before creating or updating. Reuse the matching attempt comment; create only after confirming absence. Reconcile its contents before retrying an edit. If identity or publication remains uncertain, return the report in-session without reposting. Read back and verify issue, attempt ID, revision if any and status.
- If publication or readback cannot be confirmed, mark handoff incomplete and return the report in-session with the blocker. Include the following in every report.

1. Issue, attempt ID, implementation revision if created, changed files and summary.
2. Each criterion and required check, exact commands, results, evidence, reasons for failures, skips or missing coverage, and blockers.
3. For each push, remote branch, exact SHA, CI run URL if available (otherwise workflow reference) and known status. Mark unverified reviewer-owned CI pending review.
4. Links or retrieval instructions for sanitized evidence through an authorized channel accessible to the reviewer. Local paths alone are insufficient for remote review. Inaccessible required evidence blocks handoff.
5. One status using the first matching row.

| Status | Condition |
|---|---|
| FAILED | Implementation or required verification failed, including any known required CI failure. |
| BLOCKED | A prerequisite, capability, executor-required check, authorized delivery or required evidence handoff is unavailable or incomplete. |
| READY FOR REVIEW | Executor-required checks passed and authorized delivery and evidence handoff are complete. Reviewer-owned CI may remain pending. |

Stop after reporting. Announce the report status prominently in the final response: **JOB DONE: READY FOR REVIEW**, **JOB FAILED: FAILED** or **JOB BLOCKED: BLOCKED**.
Include the issue number, revision, verified report URL and unresolved blockers, where applicable.

Executors cannot approve their own work.
The independent reviewer checks required CI for the submitted SHA and distinguishes inspected evidence from reported or inaccessible evidence. Resolve required evidence gaps before recommending acceptance.
Only the owner accepts a revision. Issue closure is a separate decision.
