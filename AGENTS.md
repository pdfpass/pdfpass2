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
- Resolve routine context mismatches without changing remotes or credentials. Preserve the existing checkout and tool context. Extra worktrees require owner approval.
- Inventory staged, unstaged and untracked changes. Preserve unrelated work and its staging state. Never stash, reset, clean or overwrite it. If isolation is unsafe, report BLOCKED in-session and stop.

### 2. Select

- **Resume first:** Before new selection, reconcile unfinished confirmed attempts with the owner decision, checkout, remote refs, evidence and issue comments. Resume only missing authorized steps under the same ID without reconfirmation; do not rerun delivered work. If authority, state or request conflicts, report BLOCKED. Otherwise select the lowest-numbered eligible migration issue; experiments require explicit selection.
- Read criteria, restrictions, comments and evidence. Check claims, assignments and ongoing work before selection and again before editing. Skip issues in progress. Stop and report BLOCKED on a conflicting claim after confirmation.
- Execution is sequential. Conflict checks do not guarantee exclusivity. If an owner-authorized coordinator is configured, follow its ownership and recovery protocol before editing; block on acquisition failure. Do not provision a coordinator.
- Require an open issue, resolved blockers and recorded owner acceptance of each prerequisite revision. Verify required capabilities before confirmation, including remote native verification.
- Before confirmation, verify local Git metadata storage and the ability to create, edit and read back an issue comment accessible to the reviewer. Use the issue comment for sanitized, publication-safe text evidence (actual command output and native check records, not summaries alone). For required evidence unsuitable for the public repository, including binary artifacts, verify an owner-authorized reviewer-accessible channel. If required evidence cannot be delivered, report BLOCKED in-session.
- Apply the latest applicable direct owner instruction or owner decision recorded through an owner-designated channel. Verify its origin, issue and relevant revision. Account identity, executor reports and reviewer recommendations alone cannot authorize changes or acceptance.
- Exclude accepted work and submissions awaiting acceptance, including integrated changes and reports without status. A later explicit owner request for rework supersedes a prior submission.
- Retry FAILED or BLOCKED attempts only on explicit owner request after blockers clear. If authority is unclear, a required capability is missing, the selected issue is ineligible or no issue qualifies, report BLOCKED in-session before confirmation and stop.

### 3. Authorize and implement

Ask "Start to implement #N?" with the selected number and wait for owner confirmation. An explicit owner instruction to implement rework or retry that issue counts as confirmation.

- Confirmation covers only that issue's implementation, required verification, task-branch commits and pushes, verification-only PR creation and closure under remote native verification, verification report and migration-only fast-forward integration into `main`.
- Immediately after confirmation, atomically save and read back a local attempt record under `git rev-parse --git-path pdfpass2/attempts` (outside tracked files). Record unique ID, issue, confirmation provenance, authorized scope/base/branch, phase, evidence locations and known comment/commit/remote identities; checkpoint before and after irreversible steps. Create and read back one issue comment with the attempt ID and IN PROGRESS marker, then update that same comment through final reporting. The confirmation authorizes this record and comment; neither grants authority. Reuse the ID on resume; owner-authorized retries/rework get new IDs. If identity cannot be saved or recovered, block without duplicate publication.
- Respect issue restrictions. Experiments follow their specified branches and delivery rules. Never integrate them into `main` under this authorization.
- Use short-lived branches prefixed with `feat-`, `fix-`, `content-`, `docs-` or `chore-`, or the specified experimental branch.
- Continue without further routine approvals. Interrupt only for a material blocker or unresolved owner decision.

### 4. Verify

- Before final delivery, run all applicable local, native and pre-delivery acceptance checks. Map each criterion to evidence for the tested commit or recorded source tree.
- Isolate verification from unrelated changes. Compare the tested tree with the delivery candidate. For differences, inspect and record the diff, rerun affected checks and justify retained results. Report BLOCKED if coverage cannot be established.
- **Remote native verification:** For unavailable native platforms, follow [remote native verification](docs/remote-native-verification.md) before confirmation.
- Remote CI is reviewer-owned unless assigned to the executor by the owner, approved issue or remote native verification. Never poll or wait for reviewer-owned CI.

### 5. Deliver

- For executor-owned CI, inspect [verification.yml](.github/workflows/verification.yml) before confirmation for the authorized trigger and deadline. Block if no trigger is authorized.
- Before each push or integration, publish and read back required sanitized evidence for completed checks or authorized artifact references in the attempt comment. Identify pending authorized remote native checks. Confirm reviewer access; block on failure. Add post-delivery evidence as available.
- Pass pre-delivery checks before pushing, except authorized remote native checks. Inspect the exact candidate diff; commit and push only authorized changes. Omit attribution trailers and generated footers. Pass all pre-integration checks before integrating.
- Before each push or integration, refresh the destination ref (use the authorized base for a new branch). Inspect the entire outgoing commit range and cumulative diff, not just the final commit; every outgoing change must be authorized. Require fast-forward and an unchanged destination at update; block on unrelated changes or divergence. Verify each resulting remote branch, SHA and tree against the verified candidate.
- Verify executor-owned CI against the delivered SHA or matching remote native verification checkout tree.
- Bound waiting by the applicable deadline. If the run cannot be identified, the result is inaccessible or the deadline expires, report BLOCKED with any run reference. If no limit applies, check once and report unresolved executor-owned CI as BLOCKED. Pending reviewer-owned CI never blocks delivery.
- A required CI failure means FAILED. Report the delivered SHA and failure. Do not roll back, rewrite history, make follow-up commits, open PRs or trigger additional workflows without separate authorization.

### 6. Report and stop

- Finalize the single attempt comment with the report, including failed or incomplete work, using the verified persisted ID. Record completion after readback. A finalized FAILED or BLOCKED attempt requires owner-authorized retry for further implementation; resume unfinished handoff without repeating work.
- After interruption or timeout, search all issue comments for the persisted ID before creating or updating. Reuse the matching attempt comment; create only after confirming absence. Reconcile its contents before retrying an edit. If identity or publication remains uncertain, return the report in-session without reposting. Read back and verify issue, attempt ID, revision if any and status.
- If publication or readback cannot be confirmed, mark handoff incomplete and return the report in-session with the blocker. Include the following in every report.

1. Issue, attempt ID, implementation revision if created, changed files and summary.
2. Each criterion and required check, exact commands, results, evidence, reasons for failures, skips or missing coverage, and blockers.
3. For each push, remote branch, exact SHA, CI run URL if available (otherwise workflow reference) and known status. Mark unverified reviewer-owned CI pending review.
4. Links or retrieval instructions for sanitized evidence through an authorized channel accessible to the reviewer. Local paths alone are insufficient for remote review. Inaccessible required evidence blocks handoff.
5. One status using the first matching row.

| Status | Condition |
|---|---|
| FAILED | Implementation or required verification failed, including any known required CI failure. |
| BLOCKED | A prerequisite, capability, executor-required check, authorized delivery or required evidence handoff is unavailable or incomplete. |
| READY FOR REVIEW | Executor-required checks passed and authorized delivery and evidence handoff are complete. Reviewer-owned CI may remain pending. |

Stop after reporting. Announce the report status prominently in the final response: **JOB DONE: READY FOR REVIEW**, **JOB FAILED: FAILED** or **JOB BLOCKED: BLOCKED**.
Include the issue number, revision, verified report URL and unresolved blockers, where applicable.

Executors cannot approve their own work.
The independent reviewer checks required CI for the submitted SHA and distinguishes inspected evidence from reported or inaccessible evidence. Resolve required evidence gaps before recommending acceptance.
Only the owner accepts a revision. Issue closure is a separate decision.

## Verification

Run from the repository root with the SDK pinned in `global.json`. Use [verification.yml](.github/workflows/verification.yml) as the authoritative source for standard CI commands.
Remote native verification may satisfy noninteractive native checks on unavailable platforms, not explicitly local or interactive checks. Block if a required platform, tool, skill or session has no authorized route.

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
