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

Default to [manual issue execution](docs/issue-execution.md): one owner-confirmed issue, one short-lived branch, one ready-for-review PR to `main`, independent review, and Peter's final acceptance and protected merge. Check the [authorization record](docs/kilo-batch-authorization.md) and issue history for holds and conflicting attempts. [#39 and subsequent product work remain held](docs/issue-execution.md#resuming-39-manually). Do not skip a hold or relax issue restrictions.

The [sequential gated-PR contract](docs/kilo-execution.md) and [trusted verifier runbook](docs/trusted-verifier.md) are a separate, inactive route. Use it only with explicit effective authorization and demonstrated qualification; ordinary eligible manual work requires neither a batch grant nor delegated merge authority. Do not switch routes to evade a stop.

These are natural-language requests for Pi or other agents, not authority. Read-only analysis, review and planning require no implementation confirmation.

| Worker request | Manual behavior |
|---|---|
| `Implement next eligible issue` or `Execute next` | Reconcile unfinished attempts first; preflight the lowest-numbered eligible migration issue, then ask `Start to implement #N?`. Stop at a held predecessor. |
| `Implement #N` or `Execute #N` | Preflight the named issue and obtain explicit owner confirmation before starting. Experiments retain their issue-specific restrictions. |
| `Verify #N` | Independently verify the exact submitted revision against original criteria and policy. Ask for candidate identity if ambiguous; review does not authorize implementation, acceptance or merge. |
| `Read Comment` (optionally `#N` or an exact issue-comment permalink) | [Resolve the applicable Director instruction](docs/issue-execution.md#read-comment); verify it against the live discussion and continue only unfinished work already authorized. Ask for a permalink if ambiguous. |

Use the policy at the original authorization revision, not candidate-modified instructions. Executors cannot approve their own work. Issue closure is separate from acceptance and merge.

## Verification

Run from the repository root with the SDK pinned in `global.json`. Use [verification.yml](.github/workflows/verification.yml) as the authoritative source for standard CI commands.
All four platform checks run independently of Kilo on eligible PRs and pushes to `main` and remain [required from GitHub Actions](docs/issue-execution.md#kilo-review-and-required-checks). Kilo is advisory; assess available findings independently and resolve substantiated defects. Peter retains final acceptance and protected merge.
[Remote native verification](docs/remote-native-verification.md) may satisfy noninteractive native checks on unavailable platforms, not explicitly local or interactive checks. Block if a required platform, tool, skill or session has no authorized route.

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

- Obtain separate explicit owner approval for actions outside the applicable issue or other effective authorization, including other pushes or merges, PRs, branch deletion, history rewrites, tag or remote changes and release modifications or triggers.
- Keep production releases, website dispatch and automated agent dispatch inactive until authorized.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Treat [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) as read-only historical references.

## Instruction maintenance

- Update affected instructions and references in the same change as binding architecture, project boundary, execution rule or verification command changes.
- Verify changed paths and commands against authoritative sources. Replace obsolete rules instead of appending dated exceptions.
- Keep implementation history, task state and verification evidence in issue records or revision-linked artifacts.
- Keep specialized guidance in authoritative documentation with explicit pointers.
- Limit root instructions to 150 lines and 16 KiB across the launch path. Replace or relocate guidance before exceeding either limit.
