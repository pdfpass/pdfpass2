# Working on PDFPass 2

## Scope

- Repository: `pdfpass/pdfpass2`, trunk `main` (continues read-only `pdfpass/PDFPass`, trunk `master`).
- Preserve the WinForms host during coexistence while introducing Avalonia incrementally; keep toolkit and OS integration at host boundaries.
- Naming: **PDFPass 2** in user-facing text, `PDFPass2` for product identifiers (`PDFPass2.exe`, `PDFPass2.*` namespaces, settings/credential/installer IDs), `pdfpassc` for the CLI, and read-only `HKCU\Software\PDFPASS` only for legacy migration.
- Cross-platform release requires verified native desktop evidence on Windows, Linux, and macOS.

## Architecture

```text
PDFPass2.sln
├── src/
│   ├── PDFPass2.Core/                    net10.0          refs: none — PDF operations, watermark font, filesystem contract (no OS APIs)
│   ├── PDFPass2.Infrastructure/          net10.0          refs: Core — OS filesystem adapter (Win paths/ACL/EFS, Unix modes, atomic staging)
│   ├── PDFPass2.Presentation/            net10.0          refs: Core — desktop workflows, localization, JSON settings & migration, host interfaces
│   ├── PDFPass2.Credentials/             net10.0          refs: Presentation — native ISecretStore adapters (Win DPAPI, macOS Keychain, Linux Secret Service)
│   ├── PDFPass2/                         net10.0-windows  refs: Core, Infrastructure, Presentation, Credentials — WinForms host (PDFPass2.exe)
│   └── PDFPass2.Cli/                     net10.0          refs: Core, Infrastructure — noninteractive CLI (pdfpassc)
└── tests/
    ├── PDFPass2.Core.Tests/              net10.0          Core & Infrastructure unit tests (incl. Unix modes)
    ├── PDFPass2.Presentation.Tests/      net10.0          presenter, dialog, localization & JSON persistence tests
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
```

Leave `PDFPASSC_EXE` unset to test the source-built CLI; set it to a published `pdfpassc.exe` path to test a published binary.

### Desktop, Sandbox, and installer checks

- **Small desktop change** — On an interactive Windows desktop, launch Release `PDFPass2.exe` detached (`dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build`) and leave it open; skip in headless sessions.
- **UI / Explorer workflows** — For desktop workflow refactors or when requested, test in Windows Sandbox using the `winapp-sandbox` and `winapp-ui-automation` skills if installed (report blocked checks if unavailable). Follow [docs/explorer-selection-smoke-test.md](docs/explorer-selection-smoke-test.md) for **Show in File Explorer**.
- **Installer** — Update `pdfpass2-inno.iss` and shipped `cmds/*.cmd` scripts (`cmds/en/` is legacy/unshipped); verify registration, shortcuts, upgrade, and uninstall in a disposable Windows VM.

## Git and releases

- `main` is the trunk. Use short-lived task branches (`feat-`, `fix-`, `content-`, `docs-`, `chore-`) and fast-forward to `main` (open a PR only on request). Omit commit attribution trailers and generated footers.
- Get explicit owner approval before pushing, opening a PR, merging, deleting branches, rewriting history, changing tags/remotes, or modifying/triggering releases.
- Production release publishing, website dispatch, and automated agent dispatch remain inactive until authorized (see [docs/legacy-github/](docs/legacy-github/README.md) and [docs/walkthrough.md](docs/walkthrough.md) as read-only historical references).
