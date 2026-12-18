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

GitHub Issues drive product development. Peter's direct request `Implement next eligible issue` (or `Execute next`) authorizes one eligible product issue, including implementation, required verification and delivery to one protected PR. Do not ask for routine reconfirmation. A direct `Implement #N` request authorizes that named issue within its approved scope. Read-only questions, issue publication, comments and bot events do not authorize execution.

Follow [issue execution](docs/issue-execution.md). Reconcile unfinished product work first; select the lowest-numbered open, not-yet-accepted Avalonia migration issue with accepted prerequisites. Check actual acceptance/integration, not issue closure alone. Exclude governance, experiments and unrelated work from the automatic queue. Do not skip a held, blocked or conflicting product predecessor. An explicit request for a separate experiment retains its issue restrictions.

**#39 restart:** Peter's direct next-issue request is also the manual resumption decision for #39 under this adopted policy, only after the agent verifies #38's accepted and integrated revision, passing post-merge CI, actual Windows Sandbox capability, no conflicting attempt, and no newer owner stop. No batch grant, Kilo reviewer, trusted publisher, separately qualified reconciler or lab qualification is required. Follow the [#39 rule](docs/issue-execution.md#39-resumption). Do not apply this exception to later holds.

The agent implements, tests, publishes evidence and opens a ready-for-review PR. Peter reviews the PR and evidence, accepts the exact candidate and performs the protected merge. A separate reviewer is optional only when Peter requests one. Never bypass required checks, self-approve, auto-merge, close issues, dispatch subsequent work or activate automation. Historical Kilo/batch and legacy execution documents are not active manual policy.

## Verification

Run from the repository root with the SDK pinned in `global.json`. Use [verification.yml](.github/workflows/verification.yml) as the authoritative source for standard CI commands.
All four platform checks are required from GitHub Actions for protected integration: `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)`, `Portable tests (macos-15)` and `Windows solution and host tests`. Peter reviews the results and retains final acceptance. No additional reviewer, external review bot or review verdict is required or awaited.
[Remote native verification](docs/remote-native-verification.md) may satisfy required noninteractive checks on unavailable platforms, not explicitly local or interactive checks. Block if a required platform, tool, skill or session has no authorized route.

### Standard checks

- **Portable (Windows, Linux, macOS)** Run the Core, Presentation and Avalonia locked restores and Release tests from `portable-tests`. On Windows use the sequence below instead.
- **Windows** Run `windows-host` first, then all three portable suites against the Release solution build with `--no-build`.
- **Presenter iteration** After locked restore, optionally run the command below. This shortcut does not replace required checks.

```text
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MainPresenterTests --verbosity quiet
```

### Conditional checks

- **CLI** Leave `PDFPASSC_EXE` unset for source-built tests. Set it to the published `pdfpassc.exe` path for binary tests.
  On Linux/macOS, pass `-p:UseDefaultPublishRuntimeIdentifier=false` for CLI locked restore/build to avoid `NU1004`. See [CLI guide](CLI-README.md).
- **Credentials** For credential storage or migration changes, or when required by the issue or release, follow [native credential checks](docs/native-credential-checks.md) with isolated stores.
- **Avalonia** For lifecycle changes on an interactive desktop, build in Release and run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build`, verifying startup, window closure and zero exit. For noninteractive CI verification, use `PDFPass2.Avalonia.Tests` and the Linux `xvfb-run` Avalonia window launch/close check in `verification.yml`; neither claims native Windows/macOS OS-shell readiness.
- **WinForms** Covered non-interactively by `windows-host` in CI. For small desktop changes on interactive Windows, launch `dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build` detached and leave it open. Skip this convenience launch in headless sessions.
- **OS-shell and pre-release desktop QA** Run applicable Windows Sandbox E2E and [Explorer selection smoke checks](docs/explorer-selection-smoke-test.md) when required by the issue. Discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills; use `winapp` from PATH or `.tools/winappcli/winapp.exe` if present. Retry `wsb` only with approved unrestricted execution if restricted PowerShell denies access. Hosted tests do not replace required interactive desktop/OS-shell QA. Defer a check only by explicit owner-approved issue-specific timing; retain the milestone/release gate.
- **Installer and shell registration** Synchronize `pdfpass2-inno.iss` with shipped `cmds/*.cmd`. Exclude legacy, unshipped `cmds/en/`.
  Verify registration, shortcuts, upgrade and uninstall in a disposable Windows VM.
- **Standalone spikes** Follow [Avalonia spike instructions](spikes/PDFPass2.Avalonia.Spike/README.md) when applicable. Standard CI excludes standalone spikes and the Windows native DPAPI harness.

## Git and release governance

- Obtain separate explicit owner approval for actions outside the direct issue authorization, including other pushes or merges, PRs, branch deletion, history rewrites, tag or remote changes and release modifications or triggers.
- Keep production releases, website dispatch and automated agent dispatch inactive until explicitly authorized.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Treat [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) as read-only historical references.

## Instruction maintenance

- Update affected instructions and references in the same change as binding architecture, project boundary, execution rule or verification command changes.
- Verify changed paths and commands against authoritative sources. Replace obsolete rules instead of appending dated exceptions.
- Keep implementation history, task state and verification evidence in issue records or revision-linked artifacts.
- Keep specialized guidance in authoritative documentation with explicit pointers.
- Limit root instructions to 150 lines and 16 KiB across the launch path. Replace or relocate guidance before exceeding either limit.
