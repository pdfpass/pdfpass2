# Working on PDFPass 2

## Scope

- Repository: `pdfpass/pdfpass2`, trunk `main` (continues read-only `pdfpass/PDFPass`, trunk `master`).
- Preserve the WinForms host during coexistence while introducing Avalonia incrementally; keep toolkit and OS integration at host boundaries.
- Naming: **PDFPass 2** in user-facing text, `PDFPass2` for product identifiers (`PDFPass2.exe`, `PDFPass2.*` namespaces, settings/credential/installer IDs), `pdfpassc` for the CLI, and read-only `HKCU\Software\PDFPASS` only for legacy migration.
- Cross-platform release requires verified native desktop evidence on Windows, Linux, and macOS.

## Issue execution

1. **Preflight.** Verify the checkout, remote destination and repository revision. Before using GitHub CLI, discover and follow the installed skill for account and repository switching; if unavailable, use CLI help and read-only checks. Select the authorized account, verify access and explicitly target `pdfpass/pdfpass2` rather than relying on a default repository. Resolve routine context mismatches using available tools; preserve existing remotes and credentials.

2. **Select and authorize.** Execute exactly one issue per execution request. When asked for the next issue, select the lowest-numbered eligible migration issue. Experimental issues require explicit selection. Read the issue, acceptance criteria and comments. Each prerequisite requires recorded owner acceptance of its implementation revision. If no eligible issue is available, or the owner-selected issue is ineligible, report BLOCKED and stop. Verify required capabilities before implementation. Ask "Start to implement #N?" using the selected issue number, and wait for owner confirmation before making implementation changes. Confirmation authorizes the selected issue's implementation, required verification, task-branch commits and pushes, fast-forward integration into `main` for migration issues, and publication of its verification report. Experimental issues remain restricted to their specified branches and delivery rules; never integrate them into `main` under this authorization. Respect issue-specific restrictions. Continue without further routine approval; obtain separate approval for operations outside this scope.

3. **Implement.** Preserve the existing checkout and tool context. Create additional worktrees only with owner authorization. Implement the selected scope and follow the repository's invariants.

4. **Verify.** Execute every applicable acceptance check and required build/test command, including applicable native checks under Desktop, Sandbox, and installer checks, without a separate request. Preserve inspectable evidence linked to the tested revision. Account for failed, skipped and unavailable checks individually. Remote CI verification belongs to the reviewer unless the issue or owner explicitly assigns it to the executor. Do not wait for or poll reviewer-owned CI.

5. **Deliver and report.** After executor-required checks pass, complete authorized commits, push and fast-forward integration. Verify the resulting remote revision. Report the issue number, implementation revision, changed files, exact verification commands, results, evidence references and unresolved blockers. After an authorized push, include the remote branch, exact pushed commit SHA, CI run URL if available (otherwise the workflow reference), and known CI status. Mark unverified reviewer-owned CI as pending review.

   - READY FOR REVIEW: all executor-required checks passed and authorized delivery and evidence handoff are complete; reviewer-owned CI may remain pending.
   - BLOCKED: a prerequisite, capability, executor-required verification or required delivery step is unavailable.
   - FAILED: implementation or required verification failed, including any known required CI failure.

   Publish the status and verification report as a comment on the selected GitHub issue under the granted authorization. Verify the posted comment by reading it back. If publication is blocked, return the report in the session and identify the blocker. Include a report for incomplete or failed work as well.

6. **Stop.** Interrupt routine execution only for a material blocker or an unresolved owner decision. End the execution request after reporting. The reviewer verifies required CI against the revision submitted for acceptance before recommending acceptance. Owner acceptance and issue closure remain separate decisions.


## Architecture

```text
PDFPass2.sln
├── src/
│   ├── PDFPass2.Core/                    net10.0          refs: none — PDF operations, watermark font, filesystem contract (no OS APIs)
│   ├── PDFPass2.Infrastructure/          net10.0          refs: Core — OS filesystem adapter (Win paths/ACL/EFS, Unix modes, atomic staging)
│   ├── PDFPass2.Presentation/            net10.0          refs: Core — desktop workflows, localization, JSON settings & migration, host interfaces
│   ├── PDFPass2.Credentials/             net10.0          refs: Presentation — native ISecretStore adapters (Win DPAPI, macOS Keychain, Linux Secret Service)
│   ├── PDFPass2/                         net10.0-windows  refs: Core, Infrastructure, Presentation, Credentials — WinForms host (PDFPass2.exe)
│   ├── PDFPass2.Avalonia/                 net10.0          refs: Presentation — Avalonia development host (PDFPass2.Avalonia.exe on Windows)
│   └── PDFPass2.Cli/                     net10.0          refs: Core, Infrastructure — noninteractive CLI (pdfpassc)
└── tests/
    ├── PDFPass2.Core.Tests/              net10.0          Core & Infrastructure unit tests (incl. Unix modes)
    ├── PDFPass2.Presentation.Tests/      net10.0          presenter, dialog, localization & JSON persistence tests
    ├── PDFPass2.Avalonia.Tests/          net10.0          Avalonia view adapter & headless lifecycle tests (incl. temporary PDFs via Infrastructure)
    ├── PDFPass2.Tests/                   net10.0-windows  CLI integration, DPAPI/Registry, ACL/EFS & WinForms UI tests
    └── PDFPass2.Credentials.NativeTests/ net10.0          isolated native credential store harness

spikes/PDFPass2.Avalonia.Spike/           net10.0          standalone (outside .sln), Avalonia 12.2.1 feasibility spike
```

See [docs/desktop-host-integration.md](docs/desktop-host-integration.md) for host contracts, threading, and persistence/migration, and [spikes/PDFPass2.Avalonia.Spike/README.md](spikes/PDFPass2.Avalonia.Spike/README.md) for spike commands.

## Invariants

- **Lockfiles** — Track all `packages*.lock.json` files and verify `--locked-mode` restores after dependency changes.
- **Localization** — Keep all `Strings*.resx` files (including the invariant fallback `Strings.resx`), `Strings.cs`, and installer translations in `pdfpass2-inno.iss` in sync.
- **Persistence & Registry** — Preserve persisted preference names, defaults, and numeric `LockAlgorithm` values. Keep owner passwords behind `ISecretStore` (never in JSON). Limit Registry access to read-only migration (`HKCU\Software\PDFPASS`; never delete legacy values without explicit approval) and Windows shell/installer integration.
- **CLI & secrets** — Keep `CLI-README.md`, `README.md`, and CLI tests in sync with CLI changes. Never commit or log real passwords, credentials, or proprietary PDFs.
- **Documentation** — Update `AGENTS.md` in the same change when altering architecture, project boundaries, or verification commands.

## Build and test

Use the .NET SDK pinned in `global.json` from the repository root. CI ([.github/workflows/verification.yml](.github/workflows/verification.yml)) runs portable and Windows checks on `main` and PRs, excluding standalone spikes and the Windows DPAPI native harness.

### Portable checks (Windows, Linux, macOS)

```text
dotnet restore tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj -c Release --no-restore
```

- **CLI on Linux/macOS** — Pass `-p:UseDefaultPublishRuntimeIdentifier=false` for `--locked-mode` restore/build of `PDFPass2.Cli.csproj` to avoid `NU1004` (its lockfile targets `win-x64` single-file). See [CLI-README.md](CLI-README.md) for smoke commands.
- **Native credentials** — Follow [docs/native-credential-checks.md](docs/native-credential-checks.md) in isolated stores; report unavailable platforms as blockers.

### Windows checks

```powershell
dotnet restore PDFPass2.sln --locked-mode
dotnet build PDFPass2.sln -c Release --no-restore
dotnet test tests/PDFPass2.Tests/PDFPass2.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj -c Release --no-build
```

Leave `PDFPASSC_EXE` unset to test the source-built CLI; set it to a published `pdfpassc.exe` path to test a published binary.

### Desktop, Sandbox, and installer checks

- **Avalonia development host** — Run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build` on an interactive desktop. Verify the **PDFPass 2 (Avalonia Development)** window appears, then close it and verify the process exits successfully. The lifecycle test uses Avalonia.Headless 12.2.1 with the real desktop lifetime and runs without a native desktop. The separate spike retains the native feasibility checks for Windows, Linux, and macOS.
  - Issue #24 adds a presenter-backed preview for two simulated samples, not real PDF or persistence workflows. See [the development command mapping and production prerequisites](docs/desktop-host-integration.md#avalonia-development-only-commands-24).
  - Issue #26 adds safe warning and overwrite previews; neither writes PDFs. The headless integration test uses generated temporary PDFs to check approval and cancellation with the real presenter.
  - Issue #22 passed the headless lifecycle test and native startup and close on Windows 11 x64 (desktop build 26300.10075 and Sandbox build 26100.10075). The Sandbox run used WinApp CLI 0.8.0 and a self-contained Release build. The title-bar Close button dismissed the window and the guest process exited with code 0. Native launch of this host on Linux and macOS remains pending.

- **Small desktop change** — On an interactive Windows desktop, launch Release `PDFPass2.exe` detached (`dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build`) and leave it open; skip in headless sessions.
- **UI / Explorer workflows** — For desktop UI or workflow changes, or when requested, run applicable native UI checks in Windows Sandbox as part of verification. Discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills before Sandbox operations. Respect their lifecycle and safety rules; report required checks as blocked if the necessary skills, tools or desktop session are unavailable. Follow [docs/explorer-selection-smoke-test.md](docs/explorer-selection-smoke-test.md) for **Show in File Explorer**.
- Use `winapp` from PATH or `.tools/winappcli/winapp.exe` in the `PDFPass2` checkout. If restricted PowerShell denies access to `wsb`, retry with approved unrestricted execution.
- **Installer** — Update `pdfpass2-inno.iss` and shipped `cmds/*.cmd` scripts (`cmds/en/` is legacy/unshipped); verify registration, shortcuts, upgrade, and uninstall in a disposable Windows VM.

## Git and releases

- `main` is the trunk. Use short-lived task branches (`feat-`, `fix-`, `content-`, `docs-`, `chore-`) and fast-forward to `main` (open a PR only on request). Omit commit attribution trailers and generated footers.
- Issue confirmation supplies owner approval for the Git operations defined in Issue execution. Obtain separate explicit owner approval for all other pushes or merges, opening PRs, deleting branches, rewriting history, changing tags/remotes, or modifying/triggering releases.
- Production release publishing, website dispatch, and automated agent dispatch remain inactive until authorized (see [docs/legacy-github/](docs/legacy-github/README.md) and [docs/walkthrough.md](docs/walkthrough.md) as read-only historical references).
