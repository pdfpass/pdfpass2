# Issue execution

This is the single active manual product workflow for [PDFPass 2](../AGENTS.md). Use GitHub Issues, a short-lived branch and a protected PR. No mandatory vendor, bot reviewer, batch grant, qualification lab, custom coordinator or delegated integration.

## 1. Select and start

A direct owner request `Implement next eligible issue` authorizes one eligible product issue and its normal implementation, checks, evidence comment, branch push and ready PR. `Implement #N` authorizes the named issue. Do not ask for another routine confirmation.

- Verify actual checkout, authenticated GitHub identity, current main and applicable GitHub protections. Preserve unrelated work; never reset, stash or clean it. Reconcile unfinished authorized product attempts, remote refs, existing PRs and evidence before selecting. Resume only missing authorized work; never duplicate an uncertain write.
- For automatic selection, inspect open migration issues, their full specifications, dependency/acceptance records and materially relevant comments. Choose the lowest-numbered issue on the planned Avalonia product sequence that has not been accepted. An open issue with an accepted and integrated revision is complete for dependency purposes. An unfinished submission awaiting acceptance is not a new task. Ignore unrelated governance, retired automation and experiments unless explicitly requested.
- Check every prerequisite, hold, competing attempt and required capability before edits. Stop at a blocked predecessor instead of skipping ahead. Verify local and native QA routes, and access to required CI and evidence. If actual Windows Sandbox is required but unavailable, report BLOCKED before editing. A direct owner command does not erase unrelated holds, grant merge authority or authorize automatic retries.
- Record an identifiable attempt on the issue (one comment, updated as needed), base and scope. Use a short-lived branch. Keep the issue specification and starting policy unchanged for evaluation. Implement only its criteria; preserve product safety.

## 2. Verify and deliver

1. Run applicable locked restore, build, tests and mandatory interactive checks [AGENTS.md](../AGENTS.md#verification) and the issue require. Associate results with the exact candidate or matching tree. Record commands, outcomes, skips, limitations and sanitized evidence. Never claim an unperformed check passed.
2. Commit and push only the verified in-scope candidate to its task branch. Refresh and verify main/base and outgoing diff first; stop on drift/conflicting work. Open a single same-repository ready-for-review PR to `main`, linking the issue without auto-closing it. Reuse an existing PR only for explicitly authorized rework. Never push to main or enable auto-merge.
3. Monitor the four required GitHub Actions platform checks and applicable [remote native checks](remote-native-verification.md) on the exact candidate/base. External review bot feedback is optional, never a gate. Confirmed defects still matter. Wait up to 30 minutes from PR creation or authorized correction unless the owner/issue sets another deadline. Do not silently rerun, retry or change the candidate.
4. Update the issue's evidence comment with candidate SHA/tree, base, PR, check/run links, relevant results and limitations. Read back the handoff and stop.

| Status | Meaning |
|---|---|
| READY FOR REVIEW | Candidate, required checks and issue evidence are complete. |
| FAILED | Implementation or any required check failed. |
| BLOCKED | Prerequisite, hold, capability, authority, delivery or evidence is missing, stale, conflicting or timed out. |

On failure/block, report the concrete cause and smallest next action. Do not start a later issue, retry a failed attempt, re-run CI or open another PR without a new owner request.

## 3. Review and integration

Peter reviews the PR and the product agent's evidence against the original issue criteria and exact candidate/base. Resolve material findings before acceptance. A separate agent review is optional, only when Peter explicitly requests it; [REVIEW.md](../REVIEW.md) is available as guidance, not an additional gate. The product agent cannot self-approve or merge.

Peter alone accepts the candidate and merges via a protected PR with an expected-head guard. Verify required checks and live protections; do not bypass them. If the candidate changes, Peter reviews the updated results. Before the next issue starts, the product agent verifies the integrated revision and successful main Verification run on that SHA. Issue closure is separate and not needed to credit accepted work. No unattended dispatch or automatic integration.

## 39 resumption

The [original #39 blocker](https://github.com/pdfpass/pdfpass2/issues/39#issuecomment-7737820602) is preserved as history: a Linux Cloud executor could not perform mandatory Windows Sandbox QA and stopped before implementation. This policy does not grant authorization merely by being merged.

After this policy is adopted on protected main, Peter's direct `Implement next eligible issue` is the explicit manual resumption and implementation authorization for #39 if and only if:

- [#38 acceptance and integration](https://github.com/pdfpass/pdfpass2/issues/38#issuecomment-7732085298), [PR #49](https://github.com/pdfpass/pdfpass2/pull/49), and its successful post-merge Verification are verified on the live repository. #38 need not be closed.
- The product agent can actually perform the #39 Windows Sandbox scenarios and publish revision-linked evidence, using the existing Windows Sandbox and Microsoft skills specified in root AGENTS.md. Windows hosted CI or Linux Xvfb does not replace this work.
- There is no conflicting attempt, newer explicit hold or unresolved prerequisite; the direct owner request is current and the agent records its scope and prerequisite evidence in the #39 attempt comment.

When these checks pass, start #39 without a second approval or qualification. If any check fails, stop before implementation and explain the blocker. Subsequent product issues retain their own dependencies and restrictions; no old Kilo grant, automation, release, or later explicit hold is activated or removed by this exception.
