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

Read the applicable execution contract before selection or implementation. Read-only analysis, reviews and planning require no implementation confirmation. Neither a role name nor a trigger grants authorization.

- **Legacy:** For an individually confirmed issue, follow [legacy issue execution](docs/legacy-issue-execution.md). Do not execute if active branch rules make the authorized delivery route incompatible; obtain an owner decision. Experiments retain their explicit issue restrictions.
- **Sequential gated PR:** Follow [sequential gated-PR execution](docs/kilo-execution.md) only under an effective [owner authorization](docs/kilo-batch-authorization.md) and demonstrated [trusted publication and integration safeguards](docs/trusted-verifier.md). Issue restrictions and this file still bind. Do not mix contracts or use a different route to evade a hold.

These are natural-language instructions, not authority or agent-specific commands. Run the [read-only compatibility check](docs/kilo-execution.md#agent-compatibility-check) in each preferred agent before adopting them there.

| Instruction | Meaning |
|---|---|
| `Execute #N` | Select the named issue; check scope, prerequisites, authority and holds before implementation. |
| `Execute next` | Reconcile unfinished attempts first; select only the next eligible issue under the applicable contract. Without valid authority, report the tentative candidate and request the applicable owner decision; do not start or skip a hold. |
| `Verify #N` | Independently assess the exact submitted revision against its original approved issue and policy. Ask for candidate identity if ambiguous. Read-only unless the effective grant delegates acceptance and immediate protected merge to this independent verifier. |

Apply the policy at the original authorization revision, not candidate-modified instructions. Executors cannot approve their own work. On the authorized sequential route, the executor stops at trusted PR delivery; the independent verifier records criterion-linked acceptance and merges without a routine owner step. Legacy delivery retains owner acceptance. Closure always requires separate authority.

## Verification

Run from the repository root with the SDK pinned in `global.json`. Use [verification.yml](.github/workflows/verification.yml) as the authoritative source for standard CI commands.
All four platform checks run independently of Kilo on eligible PRs and pushes to `main`: `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)`, `Portable tests (macos-15)` and `Windows solution and host tests`. All four are required from GitHub Actions for protected integration. Kilo Code Review is advisory: consider available findings in independent review of the exact candidate and resolve substantiated defects. An absent, delayed or adverse Kilo verdict is not an integration gate. Neither CI nor Kilo replaces independent review or Peter’s final acceptance and protected merge for [#63](https://github.com/pdfpass/pdfpass2/issues/63).
Remote native verification may satisfy noninteractive native checks on unavailable platforms through the applicable authorized execution contract, not explicitly local or interactive checks. Block if a required platform, tool, skill or session has no authorized route.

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
- **Avalonia** For lifecycle changes on an interactive desktop, build in Release and run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build`, verifying startup, window closure and zero exit. In authorized cloud/CI per-issue verification, use `PDFPass2.Avalonia.Tests` and the Linux `xvfb-run` Avalonia window launch/close check in `verification.yml`; neither claims native Windows/macOS OS-shell readiness.
- **WinForms** Covered non-interactively by `windows-host` in CI. For small desktop changes on interactive Windows, launch `dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build` detached and leave it open. Skip this convenience launch in headless sessions.
- **OS-shell and pre-release desktop QA** Outside authorized cloud per-issue deferral, run applicable Windows Sandbox E2E and [Explorer selection smoke checks](docs/explorer-selection-smoke-test.md) directly, blocking if no authorized route is available. Wherever Windows Sandbox checks are required, first discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills, use `winapp` from PATH or `.tools/winappcli/winapp.exe` if present, and retry `wsb` only with approved unrestricted execution if restricted PowerShell denies access. Under an authorized gated-PR cloud batch, genuinely OS-shell-specific interactive checks (Windows Sandbox E2E, Explorer selection/drag-and-drop, associated PDF viewer, WinForms GUI and macOS Finder) are deferred to milestone/pre-release QA unless the issue explicitly mandates immediate native shell verification.
- **Installer and shell registration** Synchronize `pdfpass2-inno.iss` with shipped `cmds/*.cmd`. Exclude legacy, unshipped `cmds/en/`.
  Verify registration, shortcuts, upgrade and uninstall in a disposable Windows VM.
- **Standalone spikes** Follow [Avalonia spike instructions](spikes/PDFPass2.Avalonia.Spike/README.md) when applicable. Standard CI excludes standalone spikes and the Windows native DPAPI harness.

## Git and release governance

- Obtain separate explicit owner approval for actions outside the applicable issue or batch authorization, including other pushes or merges, PRs, branch deletion, history rewrites, tag or remote changes and release modifications or triggers.
- Keep production releases, website dispatch and automated agent dispatch inactive until authorized.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Treat [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) as read-only historical references.

## Instruction maintenance

- Update affected instructions and references in the same change as binding architecture, project boundary, execution rule or verification command changes.
- Verify changed paths and commands against authoritative sources. Replace obsolete rules instead of appending dated exceptions.
- Keep implementation history, task state and verification evidence in issue records or revision-linked artifacts.
- Keep specialized guidance in authoritative documentation with explicit pointers.
- Limit root instructions to 150 lines and 16 KiB across the launch path. Replace or relocate guidance before exceeding either limit.
