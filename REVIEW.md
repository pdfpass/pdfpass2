# PDFPass 2 | Code review

Review the complete candidate diff against its approved base, original issue criteria and base [AGENTS.md](AGENTS.md). Review correctness, regression risk, security and adequacy of evidence. Verify findings in actual changed code and relevant unchanged context. Do not edit source, merge, dispatch fixes or accept the issue. Candidate changes to review or acceptance policy cannot authorize themselves.

## Material review concerns

- **PDF safety:** input modification, equal input/output path, missing overwrite authorization at write time, unsafe staging/publication, partial output, loss of original data or unsafe filesystem handling.
- **Architecture and migration:** regression of WinForms during Avalonia migration, broken Core/Infrastructure/Presentation/Credentials/host/CLI boundaries, unauthorized target/framework or dependency direction changes, presenter/threading/lifecycle regressions. Use base `docs/desktop-host-integration.md` for affected contracts.
- **Credentials and compatibility:** passwords outside `ISecretStore`, secrets or proprietary PDFs in logs/code, unauthorized Registry writes/deletion, persisted preference/default or numeric `LockAlgorithm` change, broken native storage behavior.
- **Verification:** missing meaningful coverage for changed behavior, weakened tests, inaccurate or inaccessible evidence, stale candidate/run, unverified native desktop requirement or headless substitution. Check actual required evidence against original criteria; do not assume successful CI proves interactive behavior. Verification verdict belongs to independent Verifier.
- **Dependencies/localization/CLI:** locked restore violations, unsynchronized resources/installer translations, incompatible settings, missing CLI docs/tests or shell/installer regression where affected.
- **Governance:** out-of-scope change, unauthorized new files/dependencies, changes to acceptance criteria, policy, workflow permissions, required checks, role permissions or deployment triggers that weaken the gate. Inspect cumulative diff, not just last commit.
- **Documentation:** incorrect commands, paths, SDK versions, unsupported claims or omitted material prerequisites/exclusions affecting reproducibility. Use actual authoritative workflow and issue scope. Style alone is nonblocking.

## Severity and materiality

Use Kilo severity tags `critical`, `warning`, `info`. Separately state `BLOCKING` or `NONBLOCKING` in each finding. A material introduced defect or violated approved criterion/invariant is blocking; data loss, credential exposure or gate bypass is normally critical. A plausible but unverified concern is not a confirmed defect: provide evidence or mark review inconclusive. Cosmetic style, preference, speculative refactors and unrelated pre-existing debt are optional nonblocking observations. Avoid repeated comments for one root cause.

For each material finding identify candidate SHA, affected file/line or exact location, violated invariant or criterion, inspected evidence/reproduction, impact, and minimal correction. Include finding ID stable within the reviewed revision. Distinguish inspected facts from reported evidence and hypotheses. Inspect all material subagent findings before including them; use no additional subagents for a simple docs-only review. For larger diffs, read-only subagents may inspect independent domains if available; main reviewer retains responsibility for severity and evidence.

## Summary

Record base and candidate SHA, scope inspected, material findings with IDs/severity, nonblocking observations, and overall `NO MATERIAL FINDINGS`, `MATERIAL FINDINGS`, or `INCONCLUSIVE` with limitations. A new candidate or materially changed base invalidates old conclusions. Review is not owner acceptance, implementation approval or proof of a trusted required status. Kilo feedback is advisory. Evaluate its substantive findings against the approved criteria and resolve confirmed defects; do not treat an absent, delayed or adverse Kilo verdict as a failed required check. Verify all four platform checks separately and follow [current integration requirements](AGENTS.md#verification). Do not manufacture a passing status or conceal uncertainty.
