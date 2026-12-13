# Working on PDFPass 2

## Scope and invariants

- Work in `pdfpass/pdfpass2` (`main`); the original `pdfpass/PDFPass` (`master`) is read-only. Preserve WinForms during incremental Avalonia migration.
- Keep Core independent of OS-specific APIs and host toolkits; Infrastructure owns OS filesystem operations, Presentation owns portable desktop workflows, Credentials supplies native secret adapters, and hosts own UI and OS integration. Keep the CLI noninteractive. Read [desktop host integration](docs/desktop-host-integration.md) before changing host contracts, threading, persistence or migration. Use the solution and project files for the current dependency graph.
- Use **PDFPass 2** in user-facing text, `PDFPass2` for product identifiers (including executable, namespaces, settings, credential and installer IDs), and `pdfpassc` for the CLI.
- Track all `packages*.lock.json` files; verify locked restores after dependency changes. Keep `Strings*.resx` (including invariant `Strings.resx`), `Strings.cs` and installer translations in `pdfpass2-inno.iss` synchronized.
- Preserve persisted preference names, defaults and numeric `LockAlgorithm` values. Keep owner passwords behind `ISecretStore`, never in JSON. Restrict Registry access to read-only migration from `HKCU\Software\PDFPASS` and Windows shell/installer integration. Preserve legacy values unless the owner explicitly approves deletion.
- Keep [CLI-README.md](CLI-README.md), [README.md](README.md) and CLI tests aligned with CLI changes. Never commit or log real passwords, credentials or proprietary PDFs.
- Update agent instructions only when a binding repository rule changes. Record implementation details, task state and verification evidence in their authoritative locations. Keep non-universal guidance behind explicit pointers.

## Issue execution

1. **Preflight.** Verify checkout, revision, remote destination and authorized GitHub identity. Before using GitHub CLI, discover and follow the installed account/repository switching skill; if unavailable, use CLI help and read-only checks. Explicitly target `pdfpass/pdfpass2` for GitHub operations. Resolve routine context mismatches without changing existing remotes or credentials.
2. **Select and confirm.** Execute exactly one issue per request. For the next issue, select the lowest-numbered eligible open migration issue. Experimental issues require explicit selection. Read the issue, acceptance criteria, comments and relevant implementation evidence. Eligibility requires recorded owner acceptance of every prerequisite's implementation revision; exclude implementations already submitted or integrated and awaiting acceptance. Check required capabilities and respect issue-specific restrictions. If no eligible issue exists or the selected issue is ineligible, report BLOCKED and stop. Ask "Start to implement #N?" with the selected number; wait for confirmation.
3. **Implement autonomously.** Confirmation authorizes implementation, required verification, task-branch commits and pushes, fast-forward integration into `main` for migration issues, and verification-report publication for the selected issue. Experimental issues follow their specified branches and delivery rules and must not integrate into `main` under this authority. Preserve the existing checkout and tool context; additional worktrees require owner approval. Continue without further routine approval. Obtain separate approval for actions outside this scope.
4. **Verify.** Execute every applicable acceptance check and required local build/test and native check without a separate request. Preserve inspectable evidence tied to the tested revision; account for each failed, skipped or unavailable check. The reviewer owns remote CI verification unless explicitly assigned to the executor by the issue or owner. Do not wait for or poll reviewer-owned CI.
5. **Deliver and report.** After executor-required checks pass, complete authorized commits, push and integration; verify the remote revision. Report issue number, implementation revision, changed files, exact verification commands, results, evidence references and blockers. Include remote branch and pushed SHA, known CI status and CI run URL if already available (otherwise the workflow reference). Mark unverified reviewer-owned CI pending review.

   - **READY FOR REVIEW:** all executor-required checks passed and authorized delivery and evidence handoff are complete; reviewer-owned CI may remain pending.
   - **BLOCKED:** a prerequisite, capability, executor-required check or delivery step is unavailable.
   - **FAILED:** implementation or required verification failed, including any known required CI failure.

   For the confirmed issue, publish the status and report as a GitHub issue comment and read it back, including for incomplete or failed work. If publication is blocked, return the report in the session and identify the blocker.
6. **Stop.** Interrupt only for a material blocker or unresolved owner decision. End the request after reporting. The reviewer verifies required CI against the submitted revision before recommending acceptance. Owner acceptance and issue closure are separate decisions.

## Verification

Run from the repository root using the SDK pinned in `global.json`. Use [.github/workflows/verification.yml](.github/workflows/verification.yml) as the authoritative CI command source. Perform local checks on the platform in use; remote CI is not a substitute for required local or native verification.

- **Portable checks (Windows, Linux, macOS):** run the locked restore and Release test commands for Core, Presentation and Avalonia from the `portable-tests` job. Native credential verification follows its separate procedure below.
- **Windows:** run the solution and host checks from the workflow, plus all three portable test suites against the Release solution build (`--no-build`). Leave `PDFPASSC_EXE` unset for source-built CLI tests; set it to the published `pdfpassc.exe` path to test a published binary.
- **CLI on Linux/macOS:** for locked restore/build of `PDFPass2.Cli.csproj`, pass `-p:UseDefaultPublishRuntimeIdentifier=false` to avoid `NU1004` from the Windows single-file lockfile. See [CLI smoke commands](CLI-README.md).
- **Native credentials:** for credential storage or migration changes, or when required by the issue or release, follow [native credential checks](docs/native-credential-checks.md) with isolated stores. Report unavailable required platforms as blockers.
- **Avalonia host:** for affected desktop lifecycle changes, run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build` on an interactive desktop; verify window startup, close and successful process exit. Headless checks and simulated previews do not establish native or production readiness. See [development command mapping and production prerequisites](docs/desktop-host-integration.md#avalonia-development-only-commands-24) and the separate [native feasibility spike](spikes/PDFPass2.Avalonia.Spike/README.md).
- **Small WinForms changes:** on an interactive Windows desktop, launch the Release host detached (`dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build`) and leave it open; skip this convenience launch in headless sessions.
- **Desktop UI or workflow changes:** automatically run applicable Windows Sandbox checks. Discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills before Sandbox operations; respect their lifecycle and safety rules. Use `winapp` from PATH or the local `.tools/winappcli/winapp.exe` if present. If restricted PowerShell denies access to `wsb`, retry with approved unrestricted execution. Report unavailable required skills, tools or desktop sessions as blockers. For output selection in Explorer, follow [Explorer smoke test](docs/explorer-selection-smoke-test.md).
- **Installer or shell-registration changes:** keep `pdfpass2-inno.iss` and shipped `cmds/*.cmd` scripts aligned (`cmds/en/` is legacy and unshipped); verify registration, shortcuts, upgrade and uninstall in a disposable Windows VM.
- **Release:** cross-platform release requires verified native desktop evidence on Windows, Linux and macOS. Standalone spike checks and the Windows native DPAPI harness are not covered by the normal CI matrix; run them when required.

## Git and releases

- Use short-lived task branches (`feat-`, `fix-`, `content-`, `docs-`, `chore-`) and fast-forward to `main` for migration work; follow explicit experimental branch rules. Omit commit attribution trailers and generated footers.
- Issue confirmation covers only the Git operations and publication defined in Issue execution. Separate explicit owner approval is required for other pushes or merges, PRs, branch deletion, history rewrites, tag/remote changes and release modifications or triggers.
- Production releases, website dispatch and automated agent dispatch remain inactive until authorized. Consult [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) only as read-only historical references.
