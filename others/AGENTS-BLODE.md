# PDFPass 2

Work in `pdfpass/pdfpass2`, trunk `main`; `pdfpass/PDFPass` (`master`) is read-only. Preserve WinForms during the incremental Avalonia migration.

## Commands

Use the SDK pinned in `global.json`. Run commands from the repository root. [Verification CI](.github/workflows/verification.yml) runs on `main` and pull requests; standalone spikes and the Windows DPAPI native harness are separate.

### Windows

```powershell
dotnet restore PDFPass2.sln --locked-mode
dotnet build PDFPass2.sln -c Release --no-restore
dotnet test tests/PDFPass2.Tests/PDFPass2.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj -c Release --no-build
```

### Portable (Windows, Linux, macOS)

```text
dotnet restore tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj --locked-mode
dotnet test tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj -c Release --no-restore
```

For targeted presenter iteration after locked restore:

```text
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MainPresenterTests --verbosity quiet
```

## Gotchas and conditional checks

- **CLI:** On Linux/macOS, pass `-p:UseDefaultPublishRuntimeIdentifier=false` for CLI locked restore/build to avoid `NU1004`. Leave `PDFPASSC_EXE` unset for source-built CLI tests; set it to the published `pdfpassc.exe` path for binary tests. See [CLI guide](CLI-README.md).
- **Avalonia host:** When applicable, run `dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build` on an interactive desktop. Verify the development window appears, closes, and the process exits successfully. Headless lifecycle tests do not establish native desktop behavior.
- **WinForms:** For a small desktop change on interactive Windows, launch `dotnet run --project src/PDFPass2/PDFPass2.csproj -c Release --no-build` detached and leave the Release host open. Skip this launch in a headless session.
- **Native UI:** Desktop UI/workflow changes require applicable Windows Sandbox checks. Discover and follow the installed `winapp-sandbox` and `winapp-ui-automation` skills before Sandbox operations. Use `winapp` from PATH or `.tools/winappcli/winapp.exe` if present; if restricted PowerShell denies access to `wsb`, retry only with approved unrestricted execution. Follow [Explorer selection smoke checks](docs/explorer-selection-smoke-test.md) for Explorer changes.
- **Credentials:** Run applicable isolated [native credential checks](docs/native-credential-checks.md); report unavailable required platforms as blockers.
- **Installer:** Keep `pdfpass2-inno.iss` and shipped `cmds/*.cmd` synchronized (`cmds/en/` is legacy and unshipped); verify registration, shortcuts, upgrade and uninstall in a disposable Windows VM.

## Conventions and boundaries

- Preserve the dependency boundaries and target frameworks in `PDFPass2.sln` and project files unless the approved issue changes them. Core is independent and has no OS APIs. Infrastructure owns OS filesystem operations; portable Presentation owns shared desktop workflows and ordinary settings; Credentials owns native secret adapters. Keep toolkit and OS integration at host boundaries.
- **Host integration:** Read [desktop host integration](docs/desktop-host-integration.md) for presenter contracts, threading, persistence, output safety and prerequisites before enabling real PDF or persistence workflows. Use [MainPresenter](src/PDFPass2.Presentation/Main/MainPresenter.cs) and [host lifecycle tests](tests/PDFPass2.Avalonia.Tests/HostLifecycleTests.cs) as exemplars. For standalone native feasibility checks, read the [Avalonia spike instructions](spikes/PDFPass2.Avalonia.Spike/README.md).
- Use **PDFPass 2** in user-facing text, `PDFPass2` in product identifiers (executable, namespaces, settings/credential/installer IDs), and `pdfpassc` for the CLI.
- Track all `packages*.lock.json` files; verify locked restores after dependency changes. Keep `Strings*.resx`, including `Strings.resx`, `Strings.cs` and installer translations synchronized.
- Preserve preference names, defaults and numeric `LockAlgorithm` values. Store owner passwords through `ISecretStore`, never JSON. Restrict Registry access to read-only migration of `HKCU\Software\PDFPASS` and Windows shell/installer integration. Never delete legacy values without explicit approval.
- Keep [CLI guide](CLI-README.md), [README](README.md) and CLI tests synchronized with CLI changes. Never commit or log real passwords, credentials or proprietary PDFs.

## Issue execution

1. **Preflight:** Verify checkout, remote, revision and authorized account. Before GitHub CLI operations, discover and follow the installed account/repository switching skill; if absent, use CLI help and read-only checks. Verify access and explicitly target `pdfpass/pdfpass2`. Resolve routine context mismatches without changing remotes or credentials.
2. **Select:** Execute one issue per request. An eligible migration issue is open, has recorded owner acceptance of every prerequisite implementation revision, has no unresolved blocker, and is not already accepted or delivered for review (including a posted verification report without a status). Select the lowest-numbered eligible migration issue; experiments require explicit selection. Read the issue, criteria and comments; verify capabilities. If no eligible issue exists or the selected issue is ineligible, report BLOCKED and stop.
3. **Authorize:** Ask "Start to implement #N?" and wait for confirmation before implementation. Confirmation authorizes implementation, required verification, task-branch commits and pushes, migration-only fast-forward integration into `main`, and verification report publication for that issue. Respect issue-specific restrictions; experiments use only their specified branches and never integrate into `main` under this authorization. Preserve the existing checkout and tool context; additional worktrees require owner approval. Continue without repeated routine approvals.
4. **Verify:** Run all applicable issue and repository checks, including native checks above, without a separate request. Retain inspectable evidence tied to the tested revision; account for failed, skipped and unavailable checks individually. The reviewer owns remote CI unless explicitly assigned to the executor by the issue or owner. Do not wait for or poll reviewer-owned CI.
5. **Deliver:** After executor-required checks pass, perform authorized commits, push and integration; verify the remote revision. Use short-lived task branches (`feat-`, `fix-`, `content-`, `docs-`, `chore-`) or the specified experiment branch. Omit commit attribution trailers and generated footers.
6. **Report and stop:** Publish one verification report on the selected issue under granted authorization, including incomplete or failed work. Include issue number, implementation revision, changed files, exact commands, results, evidence references, blockers and status. For a push, include remote branch, exact pushed SHA, CI run URL if available (otherwise workflow reference), and known CI status; mark unverified reviewer-owned CI pending review. Read back the comment. If publication is blocked, return the report in-session and identify the blocker. Interrupt routine execution only for material blockers or unresolved owner decisions. End the request after reporting.

   - **READY FOR REVIEW:** Executor-required checks passed and authorized delivery and evidence handoff complete; reviewer-owned CI may remain pending.
   - **BLOCKED:** A prerequisite, capability, executor-required check or required delivery step is unavailable.
   - **FAILED:** Implementation or required verification failed, including any known required CI failure.

The reviewer verifies required CI against the submitted revision before recommending acceptance. Owner acceptance and issue closure are separate decisions.

## Exceptional authorization and maintenance

- Obtain separate explicit owner approval for pushes or merges outside the confirmed issue, PRs, branch deletion, history rewrites, tag/remote changes and release operations. Production releases, website dispatch and automated agent dispatch remain inactive until authorized. [Historical release documentation](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) are read-only references.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Update affected agent instructions and references with architecture, boundary or verification-command changes. Verify changed paths and commands; replace obsolete rules instead of appending dated notes. Keep issue history and verification results in issue records or revision-linked evidence, not agent instructions. Root budget: 150 lines and 16 KiB across the launch path; at budget, replace or relocate a rule before adding one.
