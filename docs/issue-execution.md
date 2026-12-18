# Manual issue execution

Default procedure for [PDFPass 2](../AGENTS.md), independent of agent or vendor. Execute one issue at a time. Read-only analysis, planning and review need no implementation confirmation. The [sequential gated-PR route](kilo-execution.md) is separate and inactive; do not use it or switch routes to evade a stop. This procedure never authorizes its own adoption or changes an attempt's original policy.

## 1. Preflight

- Verify the checkout, live `main`, approved base and policy, remote destination, authenticated GitHub identity and access. Explicitly target `pdfpass/pdfpass2`. Follow the installed account/repository switching skill or use CLI help and read-only checks. Do not change credentials, remotes, protections or integrations to obtain capability.
- Check staged, unstaged and untracked changes. Preserve unrelated work and its staging; never stash, reset, clean or overwrite it. Extra worktrees require owner approval. Block if isolation is unsafe.
- Check live branch rules and the [Verification workflow](../.github/workflows/verification.yml). Confirm the authorized push and ready PR route, applicable triggers, runner and native capabilities, deadline and reviewer access to CI logs and evidence. Verify writable local Git metadata and the ability to create, edit and read back one issue comment. For evidence unsuitable for public posting, identify an owner-authorized reviewer-accessible channel. Do not create a test PR or dispatch a probe.

## 2. Reconcile and select

- **Resume first:** Reconcile unfinished attempts with the original authorization, attempt record, issue comments, sessions, refs, PRs and runs. Resume only missing authorized steps under the same ID; reconcile uncertain writes before retrying. Never replay completed work. Stop on conflicting authority, claims or unknown outcomes.
- For `Implement next eligible issue` or `Execute next`, select the lowest-numbered eligible open migration issue. Exclude accepted work and submissions awaiting acceptance, including integrated changes or reports without a status. Do not skip a held or blocked predecessor. Named requests undergo the same checks; experiments require explicit selection and retain their original branch, verification and delivery restrictions, including any prohibition on PRs, CI, dispatch or integration.
- Read the approved criteria, issue decisions, comments and evidence. Require resolved blockers and recorded owner acceptance of each prerequisite revision, including integration and required post-merge verification where applicable. Check the [authorization record](kilo-batch-authorization.md) and issue history for holds, overlapping attempts, claims and assignments. Recheck before editing. A conflict check is not a lock; honor an existing owner-authorized coordination protocol if applicable, without provisioning one.
- Verify the applicable local, interactive and [remote native](remote-native-verification.md) routes before confirmation. Stop as `BLOCKED` if any prerequisite, capability, evidence path or authority is missing. Only a new explicit owner request permits retry of a finalized `FAILED` or `BLOCKED` attempt after its blocker clears; corrections and CI reruns also require separate authorization. Preserve prior records.

## 3. Confirm and implement

Ask **Start to implement #N?** after preflight. Wait for explicit owner confirmation unless the owner already expressly authorized that issue and scope. Verify the decision's origin, issue and revision; a trigger, account name, publication or executor report is not authority.

- Confirmation covers one issue, one attempt record and evidence comment, implementation and required verification on one short-lived `feat-`, `fix-`, `content-`, `docs-` or `chore-` branch, one candidate push, one same-repository ready-for-review PR targeting `main`, monitoring its required checks and reporting. Stricter issue terms apply. It does not authorize a correction, rerun, acceptance, merge, closure, release or other write.
- Atomically save and read back a unique attempt record under `git rev-parse --git-path pdfpass2/attempts` before editing. Record confirmation provenance, approved issue and policy revisions, base, scope, branch, phase and evidence locations. Create and read back one issue comment with that ID and `IN PROGRESS`; update the same comment. Persist comment, commit, remote ref, PR and run identities as they become known. Checkpoint before and after irreversible operations.
- Continue without routine approvals. If interrupted, use the stored ID to check the complete issue comment history and live refs/PRs/runs before writing again. Reuse confirmed effects; if identity or outcome cannot be established, stop rather than duplicate a write.

## 4. Verify before pushing

- Run all applicable [local and interactive checks](../AGENTS.md#verification) and approved issue checks on an isolated candidate. Applicable Windows Sandbox and native desktop QA must run before pushing; a hosted test cannot substitute for required interactive evidence. Only authorized remote noninteractive checks and required PR CI may remain pending at delivery.
- Tie results to the candidate SHA/tree and map every criterion to a command or inspection, result and evidence. If the tested tree differs, compare the trees and rerun affected checks before delivery. Record sanitized actual output or authorized accessible artifacts and identify pending remote checks. Publish and read back completed evidence in the attempt comment **before pushing**; block if the reviewer cannot inspect it.

## 5. Deliver and verify the PR

1. Recheck live authority, approved base and remote destination. Inspect the full outgoing range and cumulative diff, commit only in-scope changes (no generated footers or attribution trailers), and push the verified candidate once to the expected task ref. Require a new task ref or an unchanged expected ref with a fast-forward update; on uncertain delivery reconcile before any further action. Read back the remote branch, SHA and tree. Never push to `main`.
2. Recheck authority and confirm `main` still matches the approved base. Open one same-repository PR directly as ready for review against `main`; identify the issue and attempt without automatic issue-closing keywords. Leave auto-merge off. Read back PR identity, state, base and head. Use this same PR for verification, independent review and Peter's protected merge; the executor neither closes nor merges it.
3. The executor monitors the six required PR checks from the sources enforced by live rules: **Kilo Code Review**, **Kilo review gate**, **Portable tests (windows-2025)**, **Portable tests (ubuntu-24.04)**, **Portable tests (macos-15)** and **Windows solution and host tests**, plus any additional required native checks. Confirm the trusted Kilo check and its current bot summary on the exact head (`Status: No Issues Found`, `Overall: NO MATERIAL FINDINGS`, no contradictory material finding or recommendation to address before merge, and zero critical/warning counts where shown). Record the check run ID and summary comment ID and update time; ambiguous or stale evidence does not count. Follow [remote evidence inspection](remote-native-verification.md#inspect-pr-evidence) for run, job, checkout and tested-tree evidence, including any synthetic merge checkout.
4. Wait at most **30 minutes from PR creation** unless the owner or issue sets a different deadline. Before handoff, recheck live `main`, PR state, head/base and evidence freshness. A changed head or stale base is not verified. Do not fix, rerun, reopen, force-push, roll back or open another PR on this confirmation.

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
- Peter alone records acceptance of the exact independently reviewed base/head/tree and merges that PR through the existing protections. Recheck live head, base, required checks and holds at merge time; do not bypass protections or enable auto-merge. Review, acceptance and integration are distinct records.
- Before progression, the independent reviewer reads back the integrated revision and verifies its tree against the accepted candidate and the successful `Verification` push run on the exact integrated `main` SHA, with applicable jobs and evidence. Missing or failed evidence blocks progression. Issue closure is separate and requires its own authority.

## Resuming #39 manually

The [authorization record and #39 hold](kilo-batch-authorization.md#replacement-record--not-authorized) and [original blocker](https://github.com/pdfpass/pdfpass2/issues/39#issuecomment-7737820602) remain binding. Adoption, a green check, available tooling, or ordinary implementation confirmation does not release them.

1. Before selection, a qualified reconciler verifies an effective replacement authorization on authoritative `main` explicitly covering the manual route for #39. Verify the authorized scope and identities, protected PR and check enforcement, independent review and owner-only integration, the [accepted and integrated #38 revision](https://github.com/pdfpass/pdfpass2/issues/38#issuecomment-7732085298) with required post-merge evidence, no conflicting attempts, and a demonstrably available Windows Sandbox route for #39's interactive QA. No batch activation or delegated merge is implied.
2. Peter must explicitly identify #39, the replacement authorization, the resolved blocker and affected attempts (or state that there are none) in the designated owner channel. Independently authenticate and verify that decision and record the linked evidence and revisions before selection. Preserve prior attempts and evidence; do not treat a proposal or an identity alone as the decision.
3. If any condition is missing, stop at #39 without implementing or skipping ahead. Once a valid release is recorded, apply ordinary preflight and confirmation. Later issues still require their own eligibility checks.
