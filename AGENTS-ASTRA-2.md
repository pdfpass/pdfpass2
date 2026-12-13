# PDFPass 2

## Scope and architecture

- Work in `pdfpass/pdfpass2` on trunk `main`. Treat `pdfpass/PDFPass` (`master`) as read-only.
- Preserve WinForms throughout the incremental Avalonia migration.
- Use **PDFPass 2** in UI and user-facing text, `PDFPass2` for executables, namespaces, settings, credential and installer IDs, and `pdfpassc` for the CLI.
- Preserve the dependency boundaries and target frameworks in `PDFPass2.sln` and project files unless the approved issue explicitly changes them.

| Component | Responsibility |
|---|---|
| Core | PDF operations and filesystem contracts. No OS APIs or UI toolkits. |
| Infrastructure | OS filesystem operations, staging, permissions and atomic publication. |
| Presentation | Portable desktop workflows, localization, ordinary settings and host contracts. |
| Credentials | Native secret-storage adapters. |
| Desktop hosts | Toolkit-specific UI and OS integration. |
| CLI | Noninteractive operation independent of desktop workflows. |

Before changing host contracts, threading, persistence, migration or PDF integration, read [desktop host integration](docs/desktop-host-integration.md).
Use [MainPresenter](src/PDFPass2.Presentation/Main/MainPresenter.cs) and [host lifecycle tests](tests/PDFPass2.Avalonia.Tests/HostLifecycleTests.cs) as implementation references.

## Compatibility and safety

- Preserve original PDFs. Require distinct input and output paths, enforce overwrite authorization at write time and preserve safe staging and publication.
- Preserve persisted preference names, defaults and numeric `LockAlgorithm` values.
- Store owner passwords through `ISecretStore`, never in JSON. Never commit or log real passwords, credentials or proprietary PDFs.
- Limit Registry access to read-only migration from `HKCU\Software\PDFPASS` and Windows shell/installer integration. Deleting legacy values requires explicit owner approval.
- Track all `packages*.lock.json` files and verify locked restores after dependency changes.
- Synchronize all `Strings*.resx` files, including invariant `Strings.resx`, with `Strings.cs` and installer translations in `pdfpass2-inno.iss`.
- Update [CLI-README.md](CLI-README.md), [README.md](README.md) and CLI tests with CLI changes.

## Issue execution

Execute one issue per implementation request. Read-only analysis, reviews and planning require no implementation confirmation.

### 1. Preflight

- Verify checkout, revision, remote destination, authorized GitHub identity and access. Explicitly target `pdfpass/pdfpass2`.
- Before GitHub CLI operations, discover and follow the installed account/repository switching skill. If absent, use CLI help and read-only checks.
- Resolve routine context mismatches without changing existing remotes or credentials.

### 2. Select

- For the next issue, select the lowest-numbered eligible migration issue. Experiments require explicit selection.
- Read the issue, acceptance criteria, comments and relevant implementation evidence. Check capabilities and respect issue-specific restrictions.
- Eligible issues must be open, free of unresolved blockers and have recorded owner acceptance of every prerequisite implementation revision.
- Exclude accepted implementations and submissions awaiting acceptance, including integrated changes and reports without a status.
- For FAILED or BLOCKED reports, check later owner decisions. Resume only when the owner explicitly requests a retry and outstanding blockers are resolved.
- If no issue qualifies, the selected issue is ineligible or a required capability is unavailable, report BLOCKED in-session and stop before confirmation.

### 3. Authorize and implement

Ask "Start to implement #N?" with the selected number. Wait for owner confirmation before implementation.

Confirmation authorizes only the selected issue's implementation, required local, native and issue-specific verification, task-branch commits and pushes, and verification report publication.
It also authorizes fast-forward integration into `main` for migration issues only.

- Follow the specified branch and delivery rules for experiments. Never integrate them into `main` under this authorization.
- Preserve the existing checkout and tool context. Additional worktrees require owner approval.
- Continue without further routine approvals. Interrupt only for a material blocker or unresolved owner decision.

### 4. Verify

- Run all applicable repository and acceptance checks without a separate request. Map every acceptance criterion to a result and inspectable evidence for the tested revision.
- Account individually for failed, skipped and unavailable checks.
- The reviewer owns remote CI unless the issue or owner explicitly assigns it to the executor. Never wait for or poll reviewer-owned CI.

### 5. Deliver

- After executor-required checks pass, complete authorized commits, pushes and integration. If fast-forward integration is impossible, stop integration and report BLOCKED.
- Use short-lived branches prefixed with `feat-`, `fix-`, `content-`, `docs-` or `chore-`, or the specified experimental branch.
- Omit commit attribution trailers and generated footers. Verify the remote branch, exact SHA and match to the tested implementation.

### 6. Report and stop

Publish one report per confirmed attempt, including incomplete or failed work. Read back the issue comment and verify its issue, revision and status.
If publication is blocked, return the report in-session and identify the blocker.

Include all applicable details:

- Issue number, implementation revision, changed files and concise implementation summary.
- For every acceptance criterion and required check, give the result and evidence or explain missing coverage. Include exact commands, reasons for failures or skips, and outstanding blockers.
- For each push, remote branch, exact SHA, CI run URL if available (otherwise workflow reference) and known CI status.
- Mark unverified reviewer-owned CI pending review. Use one status. A known required failure takes precedence over BLOCKED and READY FOR REVIEW.

| Status | Condition |
|---|---|
| READY FOR REVIEW | Executor-required checks passed and authorized delivery and evidence handoff are complete. Reviewer-owned CI may remain pending. |
| BLOCKED | A prerequisite, capability, executor-required check or required delivery step is unavailable. |
| FAILED | Implementation or required verification failed, including any known required CI failure. |

Stop after reporting. Never automatically start another issue.
The reviewer verifies required CI against the submitted revision before recommending acceptance. Owner acceptance and issue closure are separate decisions.

## Verification

Run from the repository root with the SDK pinned in `global.json`. Use [verification.yml](.github/workflows/verification.yml) as the authoritative source for standard CI commands.
Remote CI cannot replace required local or native checks. Report unavailable required platforms, tools, skills or interactive sessions as BLOCKED.

### Standard checks

- **Portable (Windows, Linux, macOS)** Run the Core, Presentation and Avalonia locked restores and Release tests from `portable-tests`. On Windows use the sequence below instead.
- **Windows** Run `windows-host` first, then all three portable suites against the Release solution build with `--no-build`.
- **Presenter iteration** After locked restore, optionally run the command below. Complete required verification before delivery.

```text
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MainPresenterTests --verbosity quiet
```

### Conditional checks

- **CLI** Leave `PDFPASSC_EXE` unset for source-built tests. Set it to the published `pdfpassc.exe` path for binary tests.
  On Linux/macOS, pass `-p:UseDefaultPublishRuntimeIdentifier=false` for CLI locked restore/build to avoid `NU1004`. See [CLI guide](CLI-README.md).
- **Credentials** For credential storage or migration changes, or when required by the issue or release, follow [native credential checks](docs/native-credential-checks.md) with isolated stores.
- **Avalonia** For lifecycle changes, build the host in Release first if needed. On an interactive desktop, run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build`.
  Verify startup, window closure and successful exit. Headless checks and simulated previews cannot establish native or production readiness.
- **WinForms** For small desktop changes on interactive Windows, launch `dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build` detached and leave it open. Skip this convenience launch in headless sessions.
- **Desktop UI and workflows** Automatically run applicable Windows Sandbox checks. First discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills.
  Use `winapp` from PATH or `.tools/winappcli/winapp.exe` if present. If restricted PowerShell denies access to `wsb`, retry only with approved unrestricted execution.
- **Explorer** Follow [Explorer selection smoke checks](docs/explorer-selection-smoke-test.md) for affected changes.
- **Installer and shell registration** Synchronize `pdfpass2-inno.iss` with shipped `cmds/*.cmd`. Exclude legacy, unshipped `cmds/en/`.
  Verify registration, shortcuts, upgrade and uninstall in a disposable Windows VM.
- **Standalone spikes** Follow [Avalonia spike instructions](spikes/PDFPass2.Avalonia.Spike/README.md) when applicable. Standard CI excludes standalone spikes and the Windows native DPAPI harness.

## Git and release governance

- Obtain separate explicit owner approval for actions outside confirmed issue authorization, including other pushes or merges, PRs, branch deletion, history rewrites, tag or remote changes and release modifications or triggers.
- Keep production releases, website dispatch and automated agent dispatch inactive until authorized.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Treat [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) as read-only historical references.

## Instruction maintenance

- Update affected instructions and references in the same change as binding architecture, project boundary, execution rule or verification command changes.
- Verify changed paths and commands against authoritative sources. Replace obsolete rules instead of appending dated exceptions.
- Keep implementation history, task state and verification evidence in issue records or revision-linked artifacts.
- Keep specialized guidance in authoritative documentation with explicit pointers.
- Limit root instructions to 150 lines and 16 KiB across the launch path. Replace or relocate guidance before exceeding either limit.
