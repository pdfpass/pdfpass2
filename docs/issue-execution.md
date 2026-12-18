# Manual issue execution

Default procedure for [PDFPass 2](../AGENTS.md), independent of agent or vendor. Execute one issue at a time. Read-only analysis, planning and review need no implementation confirmation. The [sequential gated-PR route](kilo-execution.md) is separate and inactive; do not use it or switch routes to evade a stop. This procedure never authorizes its own adoption or changes an attempt's original policy.

## 1. Preflight

- Verify the checkout, live `main`, approved base and policy, remote destination, authenticated GitHub identity and access. Explicitly target `pdfpass/pdfpass2`. Follow the installed account/repository switching skill or use CLI help and read-only checks. Do not change credentials, remotes, protections or integrations to obtain capability.
- Check staged, unstaged and untracked changes. Preserve unrelated work and its staging; never stash, reset, clean or overwrite it. Extra worktrees require owner approval. Block if isolation is unsafe.
- Check live branch rules and the [Verification workflow](../.github/workflows/verification.yml). Confirm the authorized push and ready PR route, applicable triggers, runner and native capabilities, deadline and reviewer access to CI logs and evidence. Verify writable local Git metadata and the ability to create, edit and read back one issue comment. For evidence unsuitable for public posting, identify an owner-authorized reviewer-accessible channel. Do not create a test PR or dispatch a probe.

## 2. Reconcile and select

- **Resume first:** Reconcile unfinished attempts with the original authorization, attempt record, issue comments, sessions, refs, PRs and runs. Resume only missing authorized steps under the same ID; reconcile uncertain writes before retrying. Never replay completed work. Stop on conflicting authority, claims or unknown outcomes.
- For `Implement next eligible issue` or `Execute next`, select the lowest-numbered eligible open migration issue. Exclude accepted work and submissions awaiting acceptance, including integrated changes or reports without a status. Do not skip a held or blocked predecessor. Named requests undergo the same checks, except that a submission awaiting acceptance may be selected for rework only when the owner explicitly authorizes rework of that exact revision. Experiments require explicit selection and retain their original branch, verification and delivery restrictions, including any prohibition on PRs, CI, dispatch or integration.
- Read the approved criteria, issue decisions, comments and evidence. Require resolved blockers and recorded owner acceptance of each prerequisite revision, including integration and required post-merge verification where applicable. Check the [authorization record](kilo-batch-authorization.md) and issue history for holds, overlapping attempts, claims and assignments. Recheck before editing. A conflict check is not a lock; honor an existing owner-authorized coordination protocol if applicable, without provisioning one.
- Verify the applicable local, interactive and [remote native](remote-native-verification.md) routes before confirmation. Stop as `BLOCKED` if any prerequisite, capability, evidence path or authority is missing. Only a new explicit owner request permits retry of a finalized `FAILED` or `BLOCKED` attempt after its blocker clears. The owner may separately authorize rework of an already-submitted candidate, identifying the exact revision and permitted changes and delivery. Use a new linked attempt ID and evidence comment; preserve the prior attempt and its results. Reuse the existing PR for an authorized correction; CI reruns also need separate authorization.

### Read Comment

1. Resolve the target in `pdfpass/pdfpass2`: use the exact issue-comment permalink if supplied, otherwise the explicit `#N` or the active issue. Read the live issue and its full discussion. Without a permalink, find the latest applicable **Director instruction** for the current phase or revision, not the newest comment or a Worker update. If the issue or instruction is ambiguous, ask for an exact permalink and stop.
2. Verify the instruction’s origin, whether it was edited or superseded, and its applicability and scope against the live issue, governing policy, owner decisions, holds and attempt state. A heading or account name alone does not establish origin or authority. If provenance, freshness or prior progress cannot be established, or the instruction conflicts with those records, report the blocker and stop.
3. Report the permalink and next authorized step or blocker. Continue only unfinished work already authorized under the governing policy; never replay a completed action or retry an uncertain write without reconciliation. Neither the command nor the comment grants authority, changes scope, lifts a hold or triggers dispatch. Keep Worker evidence in the existing attempt comment and technical review on the PR.

## 3. Confirm and implement

Ask **Start to implement #N?** after preflight. Wait for explicit owner confirmation unless the owner already expressly authorized that issue and scope. Before the first write, verify the latest applicable owner decision, its origin, issue, revision and scope, and check for withdrawal, supersession or a hold. Stop if the decision is no longer effective or cannot be verified. A trigger, account name, publication or executor report is not authority.

- Confirmation covers one issue, one attempt record and evidence comment, implementation and required verification on one short-lived `feat-`, `fix-`, `content-`, `docs-` or `chore-` branch, one candidate push, one same-repository ready-for-review PR targeting `main`, monitoring its required checks and reporting. Stricter issue terms apply. It does not authorize a correction, rerun, acceptance, merge, closure, release or other write.
- Atomically save and read back a unique attempt record under `git rev-parse --git-path pdfpass2/attempts` before editing. Record confirmation provenance, approved issue and policy revisions, base, scope, branch, phase and evidence locations. Create and read back one issue comment with that ID and `IN PROGRESS`; update the same comment. Persist comment, commit, remote ref, PR and run identities as they become known. Checkpoint before and after irreversible operations.
- Continue without routine approvals. If interrupted, use the stored ID to check the complete issue comment history and live refs/PRs/runs before writing again. Reuse confirmed effects; if identity or outcome cannot be established, stop rather than duplicate a write.

## 4. Verify before pushing

- Run all applicable [local and interactive checks](../AGENTS.md#verification) and approved issue checks on an isolated candidate. Applicable Windows Sandbox and native desktop QA must run before pushing; a hosted test cannot substitute for required interactive evidence. Only authorized remote noninteractive checks and required PR CI may remain pending at delivery.
- Tie results to the candidate SHA/tree and map every criterion to a command or inspection, result and evidence. If the tested tree differs, compare the trees and rerun affected checks before delivery. Record sanitized actual output or authorized accessible artifacts and identify pending remote checks. Publish and read back completed evidence in the attempt comment **before pushing**; block if the reviewer cannot inspect it.

## 5. Deliver and verify the PR

1. Recheck live authority, approved base and remote destination. Inspect the full outgoing range and cumulative diff, commit only in-scope changes (no generated footers or attribution trailers), and push the verified candidate once to the expected task ref. Require a new task ref or an unchanged expected ref with a fast-forward update; on uncertain delivery reconcile before any further action. Read back the remote branch, SHA and tree. Never push to `main`.
2. Recheck authority and confirm `main` still matches the approved base. For initial delivery, open one same-repository PR directly as ready for review against `main`; identify the issue and attempt without automatic issue-closing keywords. For authorized rework, link the correction evidence in the issue and verify the existing PR updated to the new head; do not open another PR. Leave auto-merge off. Read back PR identity, state, base and head. Use this same PR for verification, independent review and Peter's protected merge; the executor neither closes nor merges it.
3. The executor monitors all checks required by live protections and any additional required native checks. Record available [advisory Kilo feedback](#kilo-review-and-required-checks) for the exact head separately from the four mandatory platform results; do not wait for a Kilo verdict. Follow [remote evidence inspection](remote-native-verification.md#inspect-pr-evidence) for run, job, checkout and tested-tree evidence, including any synthetic merge checkout.
4. Wait at most **30 minutes** from PR creation for initial delivery or from the corrected PR head update for an authorized correction, unless the owner or issue sets a different deadline. Before handoff, recheck live `main`, PR state, head/base and evidence freshness. A changed head or stale base is not verified. Do not fix, rerun, reopen, force-push, roll back or open another PR on this confirmation.

## 6. Report and stop

Finalize and read back the single attempt comment, then checkpoint completion. Include issue and attempt ID; changed paths; candidate, base and tested tree; each criterion and check with commands, results, skips and blockers; pushed ref; PR, run and job links; and reviewer-accessible evidence. Local paths alone do not suffice. If readback fails, report the incomplete handoff in-session without reposting.

| Report (first match) | Condition |
|---|---|
| `JOB FAILED: FAILED` | Implementation or a required check failed. |
| `JOB BLOCKED: BLOCKED` | Prerequisite, authority, capability, delivery or evidence is missing, stale, inaccessible or timed out. |
| `JOB DONE: READY FOR REVIEW` | All required executor checks passed, the authorized PR is open on the verified revision and the evidence is accessible. |

Stop after reporting; do not accept, merge, close, release a hold or start the next issue.

## 7. Independent review and owner integration

- An independent reviewer uses the original issue and base policy and [REVIEW.md](../REVIEW.md) to inspect the complete diff and map every criterion to evidence on the current head/base and tested tree. Independently inspect all required checks, their trusted sources, relevant output and applicable native evidence. A changed head, stale base, unresolved material finding or evidence gap blocks acceptance until reverified. A green gate is not acceptance.
- Peter alone records acceptance of the exact independently reviewed base/head/tree and merges that PR through existing protections. Recheck live head, base, required checks and holds at merge time. Use a protected merge operation that rejects a head other than the accepted SHA (for example, `gh pr merge --match-head-commit <accepted-head-sha>`). Do not bypass protections or enable auto-merge. Review, acceptance and integration are distinct records.
- Before progression, the independent reviewer reads the resulting integration SHA from the merged PR, verifies it against `main` and its tree against the accepted candidate, and inspects the successful `Verification` push run on that exact SHA, with applicable jobs and evidence. Missing or failed evidence blocks progression. Issue closure is separate and requires its own authority.

## Kilo review and required checks

Kilo Code Review is advisory. Record available feedback for the exact candidate and independently assess substantive findings against the approved criteria. Resolve verified material defects; a missing, delayed, adverse or inconclusive Kilo verdict alone neither blocks nor approves delivery or integration.

Following the [verified #63 transition](https://github.com/pdfpass/pdfpass2/issues/63#issuecomment-7852165351), both jobs in [Verification](../.github/workflows/verification.yml) run independently of Kilo. [Ruleset 29529223](https://github.com/pdfpass/pdfpass2/settings/rules/29529223) requires `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)`, `Portable tests (macos-15)` and `Windows solution and host tests`, all from GitHub Actions (15368), with strict up-to-date protection. Verify live protections on each attempt. A required failure is `FAILED`; do not bypass protections or fabricate results.

## Resuming #39 manually

The [#39 hold and original blocker](https://github.com/pdfpass/pdfpass2/issues/39#issuecomment-7737820602) remain binding. Stop at #39 until this policy is adopted on protected `main` and Peter separately authorizes aligning the conflicting #39 terms (qualified reconciler and independent verification of the release) and those terms are updated. Neither this policy nor its PR edits #39 or releases its hold.

1. Before selection, verify the [accepted and integrated #38 revision](https://github.com/pdfpass/pdfpass2/issues/38#issuecomment-7732085298) and required post-merge evidence, actual Windows Sandbox availability for #39's required QA, and absence of conflicting attempts.
2. Peter must then explicitly authorize manual resumption of #39. Use the normal owner-confirmation process to verify the origin of this separate decision. Record the decision, applicable revision and prerequisite evidence on #39. Read the record back and verify it is still effective before selection. A generic implementation request or account name is insufficient. No replacement batch grant, separately qualified reconciler, special channel or autonomous executor qualification is required for the future manual route.
3. If any condition is missing, stop without implementing or skipping ahead. After a valid release, apply normal selection and implementation confirmation, including mandatory native QA, live protected checks, independent implementation review and Peter's acceptance and merge. Later holds remain in force.
