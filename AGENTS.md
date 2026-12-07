# Working on PDFPass 2

## Migration scope

- Destination: `pdfpass/pdfpass2`, trunk `main`. Source: `pdfpass/PDFPass`, trunk `master`, read-only.
- Issue #15 imported the pinned source baseline. Keep the destination AGENTS.md and its owner changes authoritative. Verify the architecture, paths, and checks below against the actual checkout.
- Preserve the existing WinForms host during coexistence. Introduce Avalonia incrementally through accepted issues. Reuse Core and Presentation; do not duplicate PDF processing or workflow logic. Keep new toolkit and OS-specific integration at host boundaries.
- Check the pinned source implementation before proposing new work. Verify the actual checkout and test evidence rather than assuming preparation is complete.
- Once the owner accepts the Windows spike (#19), the Linux (#20), macOS (#21), and minimal host (#22) issues can proceed independently, one issue per invocation. Successful native evidence on all three platforms is required before cross-platform release.

## GitHub issue execution

Use the reusable prompt `Implement the next eligible GitHub issue according to AGENTS.md.` Follow these steps for each invocation.

1. Inspect open issues and prerequisite evidence. Choose the lowest-numbered eligible issue unless the owner specifies another eligible issue. A prerequisite is accepted only when the owner has explicitly accepted its integrated revision in the issue (or closed it as completed with that evidence). An agent report alone is not acceptance. An issue recorded as blocked is ineligible until the blocker is resolved or the owner approves a revised dependency; do not treat it as completed. Independent eligible work may proceed on the next invocation. If none is eligible, report why and stop.
2. Read its specification, acceptance criteria and relevant comments.
3. Implement its "Work to Be Done" within the defined scope.
4. Run required build, tests and acceptance checks.
5. Report results, evidence, blockers and changed files.

Execute exactly one issue per invocation. Stop after reporting.
Never bypass dependencies or self-approve acceptance. Report READY FOR REVIEW, BLOCKED or FAILED; a missing check is not a pass.
Do not push, merge, close issues or activate VASE without owner authorization.

## Architecture documentation maintenance

For every issue, assess whether the change affects architecture, dependencies, project structure, engineering conventions or verification procedures.

If affected, update AGENTS.md within the same change.

Document implemented architecture only. Remove obsolete instructions and avoid duplication.

Report documentation changes or confirm that none are required.

## Architecture and portability

- Use PDFPass 2 in user-facing text. Preserve existing executable names, settings and credential storage identifiers, Registry keys, and release asset names for compatibility.

- **Core** (`src/PDFPass2.Core/`, `net10.0`) owns shared PDF locking, unlocking, watermarking, password generation, and input validation in `PdfUtils.cs`. It uses `IPdfFileSystem` for path comparison and staged output. Core has no project references.
- **Infrastructure** (`src/PDFPass2.Infrastructure/`, `net10.0`) implements Core's filesystem contract for the CLI and WinForms. It owns filesystem OS detection, Windows path normalization, Windows ACL and EFS handling, Unix file modes, and staged output publication and cleanup.
- **Presentation** (`src/PDFPass2.Presentation/`, `net10.0`) references Core. It owns desktop workflows, output naming, dialog sequencing, localization, and preference defaults. Reuse `Main/MainPresenter.cs` and `Pdf/DesktopLock.cs` for shared workflow and desktop lock settings. Keep view, dialog, shell, and settings interactions behind `IMainView`, `IMainDialogs`, `IOutputShell`, `ISettingsStore`, and `ISecretStore`.
- **Credentials** (`src/PDFPass2.Credentials/`) implements `ISecretStore` for current-user Windows DPAPI, macOS Keychain and Linux Secret Service through `SecretStores.ForCurrentUser()`. Reuse these adapters after platform verification; do not duplicate them. Keep owner passwords outside JSON and use isolated test stores for verification.
- **WinForms host** (`src/PDFPass2/`, `net10.0-windows`) references Presentation, Core, and Infrastructure. `Program.cs` wires `Main/FrmMain.cs` to the presenter and supplies its PDF operations and Windows adapters. Keep WinForms-specific controls, native dialogs, clipboard, Windows shell and Registry integration here. Reuse shared credential adapters; keep toolkit dependencies in their respective hosts. The Debug build produces PDFPass2.exe for Rider. Release builds and packages use PDFPass.exe.
- **CLI** (`src/PDFPass2.Cli/`, `net10.0`) references Core and Infrastructure and links the shared `Properties/AssemblyInfo.cs` source for version metadata. Keep command parsing, password input, output, and exit codes in the CLI. Keep CLI operations noninteractive and independent of the desktop runtime.

- **Avalonia feasibility spike** (`spikes/PDFPass2.Avalonia.Spike/`, `net10.0`) is a standalone project outside `PDFPass2.sln`. It pins Avalonia Desktop and Fluent to 12.2.1 and has no production project references. Use the same [spike source and locked restore, publish and smoke-test instructions](spikes/PDFPass2.Avalonia.Spike/README.md) for all three feasibility checks.

Keep Core, Infrastructure, Presentation, and CLI on platform-neutral targets with portable dependencies. The `win-x64` RID is used for release packaging. Keep OS detection, native calls, and platform-specific filesystem APIs out of Core. Compose `new PdfUtils(new PdfFileSystem())` at each host boundary. Reuse Core for PDF operations across entry points and Presentation for workflow rules across desktop hosts.

Create and load a `SettingsState` for each desktop host. Pass it explicitly to `MainPresenter`, the preferences UI, and `PdfFileProcessor` when using the synchronous processor. Keep the preference names, defaults, and persisted numeric values of `LockAlgorithm` compatible with existing JSON settings and Registry migration.

### Dialog contracts

Preserve the `Task`-based `IMainDialogs` API. Await dialog completion before refreshing views, writing files, or continuing the workflow. Warning and overwrite dialogs return `true` for Yes. Password prompts return `null` on cancellation and honor `allowPasswordReveal`. Keep WinForms modal dialogs on the UI thread and complete their tasks after the dialogs close. Await presenter calls in UI event handlers and reserve `async void` for those handlers.

## Find the code

- **Desktop** — Start with `src/PDFPass2.Presentation/Main/MainPresenter.cs` for workflow changes and the corresponding feature folder in `src/PDFPass2/` for UI changes. Keep WinForms forms paired with their designer and resource files. Shared strings live in `src/PDFPass2.Presentation/Resources/`. Preserve `<RootNamespace>PDFPass</RootNamespace>` in `PDFPass2.Presentation.csproj` so `LocalizationService` resolves `PDFPass.Resources.Strings`. Inject a localization instance per desktop host. Keep `src/PDFPass2/Properties/AssemblyInfo.cs` intact for the linked CLI build.
- **Preferences** — Start with `SettingsState.cs`, `SettingsPreferences.cs`, and `JsonSettingsStore.cs` under `src/PDFPass2.Presentation/Preferences/`. Persist ordinary preferences in the versioned `LocalApplicationData/PDFPass/settings.json` file using the shared write lock and atomic replacement. Keep the owner password behind `ISecretStore` and out of the persistence model. Windows uses current-user DPAPI in a separate binary file through the Credentials project. `LegacyRegistrySettings.cs` imports the old preferences and password from `HKCU\Software\PDFPASS` read-only and records completion after verification. Preserve the legacy values until the owner explicitly approves deletion. Keep Registry use limited to migration and Windows shell and installer integration.
- **PDF processing** — Trace `MainPresenter` and `src/PDFPass2.Cli/Program.cs` into `PdfUtils` before changing shared behavior.
- **CLI** — `src/PDFPass2.Cli/` builds `pdfpassc` (`pdfpassc.exe` on Windows). Keep `src/PDFPass2.Cli/`, `CLI-README.md`, `README.md`, and `tests/PDFPass2.Tests/CliTests.cs` in sync when changing arguments, stdin password input, environment-variable fallback, overwrite behavior, stdout, stderr, or exit codes. Exercise the CLI as a child process with generated PDFs and temporary output paths.

## Make a change

- Enable and respect `<Nullable>enable</Nullable>` across all projects, `<EnableNETAnalyzers>true</EnableNETAnalyzers>` (`latest`) on `src/PDFPass2/PDFPass2.csproj`, and `net10.0` portability in Core, Presentation, and CLI. Keep all four localization cultures (`sk-SK`, `en`, `cs-CZ`, `fi-FI`) in sync across `src/PDFPass2.Presentation/Resources/Strings*.resx` (and `pdfpass2-inno.iss` for installer text).
- Preserve uncommitted work. Limit refactoring and formatting to the task, verify bug fixes through the affected entry point, and ask the owner when an unresolved choice would change observable behavior.
- Prefer the stdin password options (`--user-password-stdin`, `--owner-password-stdin`, `--password-stdin`) documented in `CLI-README.md` for automation, using `PDFPASSC_*` environment variables only as a fallback. Keep credentials, real passwords, and proprietary PDFs out of fixtures, logs, and commits.

## Git and GitHub

- `main` is the trunk. Keep it releasable. Integrate small changes frequently through short-lived task branches.
- Before starting a new task, fetch `origin` and fast-forward local `main` to `origin/main`. Create the task branch from `main`. Continue on the existing branch for the same task. Use a separate worktree if the active checkout has unrelated changes.
- Use the owner's branch name when supplied. Otherwise use lowercase kebab-case with a `feat-`, `fix-`, `content-`, `docs-`, or `chore-` prefix. Write clear commit messages without attribution trailers or generated footers.
- Run the required local checks and fetch before integrating. If `origin/main` advanced, update the task branch and rerun the affected checks. Integrate by fast-forwarding local `main` to the checked commit and pushing to `origin/main`.
- Open a PR only at the owner's request. If using a PR, target `main` and merge the checked head after required CI passes, using the repository's configured merge method or the method the owner specifies.
- Get explicit owner approval before pushing, opening a PR, merging, or deleting a branch. One request can authorize multiple steps.
- After integration, fetch and verify the changes on `origin/main`. If commit IDs changed, verify the integrated diff. When the task checkout can be safely synchronized, switch to `main`, run `git merge --ff-only origin/main`, and verify that the worktree is clean and both refs match. Preserve unrelated work before switching.
- With cleanup approval, remove the completed local task branch and dedicated worktree after verifying integration. Remote branch deletion requires separate approval.
- Keep credentials and authenticated remote URLs out of commands shown to users, logs, and commits. Get explicit approval before rewriting history, changing tags or remotes, or triggering or modifying releases. Avoid `git reset --hard`, `git clean -fd`, and force pushes.

## Build and test

The [verification workflow](.github/workflows/verification.yml) runs on pushes to `main` and on pull requests targeting `main`. It uses the SDK pinned in `global.json` for locked restores, runs the Core and Presentation suites on Windows, Ubuntu and macOS, runs the isolated Linux Secret Service and macOS Keychain harnesses, and builds the full solution and tests the source-built Windows host and CLI on Windows. Verify the run for the integrated revision before owner acceptance of #18 and record any explicitly approved missing-evidence waiver.

After the source baseline is imported, use the exact SDK pinned in `global.json` and run commands from the repository root. For bootstrap and documentation-only issues, run checks applicable to the available files and the issue acceptance criteria; report any unavailable checks. For changes to shared projects, review target frameworks, project and package references, and OS API calls against the portability boundaries above.

In the Windows sandbox, PowerShell can emit `InitializeDefaultDrives` during startup when it cannot resolve a mapped drive. Check the command’s exit code and output before treating the warning as a blocker. For `rg`, exit code `1` means no matches. If a PowerShell drive is missing, use absolute local paths for filesystem commands.

### Portable checks

Run the Core and Presentation suites directly on Windows, Linux, or macOS. Core tests cover PDF operations, password generation, and Infrastructure's production staging adapter, including Unix file modes on Linux and macOS. Presentation tests use fake host adapters and generated PDFs to exercise workflows and pending dialog decisions. For a CLI source build and smoke run, follow [CLI-README.md](CLI-README.md). For native credential changes, inspect `tests/PDFPass2.Credentials.NativeTests/` and the pinned source CI reference; exercise applicable native checks in isolated stores and record unavailable platforms as blockers.

```text
dotnet restore tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore
```

### Windows checks

Run the full solution build and all three suites on Windows. `PDFPass2.Tests` covers the CLI child process and Windows-specific persistence and output protection.

```powershell
dotnet restore PDFPass2.sln --locked-mode
dotnet build PDFPass2.sln -c Release --no-restore
dotnet test tests/PDFPass2.Tests/PDFPass2.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-build
```

For local changes, leave `PDFPASSC_EXE` unset so integration tests launch the CLI from the matching build configuration. To test a published executable, set `PDFPASSC_EXE` to its full path for the test process.

### Desktop and installer checks

- **Small desktop behavior change** — On an interactive Windows desktop, launch the built Release app detached (e.g., `dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build` or the built `PDFPass.exe`) and leave PDFPass 2 open for the user to test; in headless or non-interactive sessions, report that manual launch was skipped.
- **Automated UI checks** — Run these when requested or when a refactor restructures a desktop workflow or affects several workflows. Exercise the affected workflows in Windows Sandbox using the local `winapp-sandbox` and `winapp-ui-automation` skills when installed (the CLI lives at `.tools/winappcli/winapp.exe` if not on `PATH`). Pass `--on sandbox` to WinApp `run`, `unregister`, and `ui` commands (`target` subcommands take positional `sandbox`).
- **Explorer selection smoke test** — Follow [Verify output selection in Windows Sandbox](docs/explorer-selection-smoke-test.md) when changing **Show in File Explorer**.
- **Sandbox lifecycle** — Use one instance at a time. Leave an unrelated running instance open and report which checks it blocks. Report checks blocked by an unavailable skill, CLI, or sandbox. Follow `winapp-sandbox` lifecycle and failure-preservation rules: do not close or stop a Sandbox without user consent (and keep it running if artifact delivery fails).
- **Installer changes** — Update `pdfpass2-inno.iss` and the shipped helper scripts in `cmds/` (`register-context-menu.cmd`, `unregister-context-menu.cmd`, `create-desktop-shortcut.cmd`; `cmds/en/` is legacy/unshipped) as needed. Test registration, shortcuts, upgrade, and uninstall in a disposable Windows VM. Report which checks ran and any gaps.

## Package and release

- PDFPass 2 production release publishing, website dispatch, and automated agent dispatch remain inactive until explicitly authorized. Legacy automation is archived as inactive references under `docs/legacy-github/`.
- Treat the following as legacy compatibility requirements, not authorization to publish or modify production releases.
- For legacy packaging compatibility, reference the restore, publish, and packaging steps in `docs/legacy-github/workflows/ci.yml`. Use the current project paths (`src/PDFPass2/PDFPass2.csproj`, `src/PDFPass2.Cli/PDFPass2.Cli.csproj`, `src/PDFPass2.Core/Fonts/`) when adapting those archived steps. Both the portable ZIP and the per-user Inno Setup 7.1.1 installer (`pdfpass2-inno.iss`, built with `/DMyAppVersion=<version>` from staged `release-zip\pdfpass-portable\*`) contain the self-contained Windows x64 `PDFPass.exe`, `pdfpassc.exe`, and `NotoSans-OFL.txt` (from `src/PDFPass2.Core/Fonts/`); the portable ZIP also includes the three shipped `cmds/*.cmd` scripts. Track all `packages.lock.json` files, including the Avalonia spike, host and test projects. After dependency changes, verify applicable locked restore and publish targets.
- Preserve legacy published releases and tags. When release migration is authorized, preserve draft staging, tag, asset and checksum verification, version monotonicity and the manual release gate. Review the original release workflow as read-only reference.
- Preserve the checksum format and the three legacy Windows release assets used by the website, `PDFPass-portable.zip`, `PDFPass-installer.exe`, and `SHA256SUMS.txt`. Do not send `app-release-published` to `pdfpass-web` from PDFPass 2 until cutover and integration are explicitly approved.
