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

- Verify checkout, revision, remote destination, authorized GitHub identity and access for `pdfpass/pdfpass2`. Before GitHub CLI use, follow the installed account/repository switching skill, or use CLI help and read-only checks if absent.
- Resolve routine mismatches without changing remotes or credentials. Preserve checkout and tool context. Extra worktrees need owner approval. Inventory staged, unstaged and untracked changes. Preserve unrelated work and staging. Never stash, reset, clean or overwrite it. Block if isolation is unsafe.

### 2. Select

- **Resume first:** Reconcile unfinished confirmed attempts with owner decisions, checkout, refs, comments and evidence. Resume only missing authorized steps under the same ID. Block on conflict or uncertain authority. Otherwise select the lowest-numbered eligible migration issue. Experiments require explicit selection.
- Require an open issue, resolved blockers and recorded owner acceptance of each prerequisite revision. Read criteria, restrictions, comments and evidence. Skip issues in progress. Check claims, assignments and ongoing work before selection and again before editing. Block on conflicting claims.
- Execute sequentially. Checks do not guarantee exclusivity. When an owner-authorized coordinator is configured, follow its ownership and recovery protocol before edits. Block if acquisition fails. Do not provision one.
- Before confirmation verify required capabilities, including remote native verification, local Git metadata and issue-comment create, edit and readback. Publish sanitized actual command output and native check records. Verify an owner-authorized reviewer-accessible channel for evidence unsuitable for the public repository. Block if a required capability, eligible issue or evidence route is unavailable.
- Verify the origin, issue and revision of applicable owner decisions. Account identity, executor claims and reviewer recommendations confer no authority. Skip accepted work and submissions awaiting acceptance, including integrated changes and reports without status. An explicit owner-authorized retry or rework supersedes a prior submission. For FAILED or BLOCKED attempts, clear blockers and obtain explicit owner authorization before retrying except for eligible rework below.

### 3. Authorize and implement

Ask "Start to implement #N?" and wait for owner confirmation. An explicit owner instruction to implement rework or retry that issue counts as confirmation.

- Confirmation covers one issue, required verification, task-branch commits and pushes, verification-only PR creation and closure under remote native verification, reporting and migration-only fast-forward integration into `main`. Apply issue restrictions. Experiments use their specified branches and delivery rules and never integrate into `main` under this authority.
- On confirmation, atomically save and read back a local record under `git rev-parse --git-path pdfpass2/attempts`. Include unique attempt ID, issue, confirmation provenance, authorized scope/base/branch, phase, evidence locations and known comment/commit/remote identities. Checkpoint before and after irreversible steps. Create and read back one IN PROGRESS issue comment with the attempt ID before edits. Update it through final reporting. Records and comments confer no authority. Reuse an ID on resume and use a new ID for rework or retry. Block without duplicate publication if identity cannot be saved or recovered.
- Use short-lived `feat-`, `fix-`, `content-`, `docs-` or `chore-` branches or the specified experimental branch. Continue without routine approvals. Interrupt for material blockers or unresolved owner decisions.

#### Docs-only pilots

- Use this route only when the owner explicitly approves a docs-only pilot issue, its criteria, base, pilot branch, named executor, coordinator, separate verifier and reviewer contexts, and budget. One approval authorizes dispatch, execution on that branch, independent verification, one in-scope rework attempt, and final review. The coordinator records that approval and checks readiness before dispatch. Limit changes to the documentation specified in the issue. Changes to binding instructions, code, configuration, CI, or deployment require separate approval.
- The verifier works in a read-only context separate from the executor. Check the original criteria, submitted SHA and actual evidence. Return PASS, REWORK with criterion-linked findings, or BLOCKED. On the first REWORK, dispatch one new attempt from the unchanged, verified pilot branch head within the original scope and budget. Preserve the earlier attempt. Reverify the new SHA. An unfinished handoff resumes under its existing ID and does not consume rework.
- A separate read-only reviewer checks the final candidate diff, verifier findings, required CI if applicable, and compliance with evidence timing. Report an advisory verdict and evidence links. Escalate unresolved access, conflicting state, scope changes, budget exhaustion, a second rejection or a policy exception. Evidence added after a push cannot satisfy the pre-push gate. Keep delivery on the pilot branch. PRs, integration, closure, releases and dispatch outside the approved pilot require separate authority.

### 4. Verify

- Map each criterion to actual evidence from all applicable local, native and pre-delivery checks at the tested commit or recorded tree. Isolate unrelated changes. Compare the tested tree and delivery candidate, inspect and record differences, rerun affected checks and justify retained results. Block when coverage is unavailable.
- Follow [remote native verification](docs/remote-native-verification.md) before confirmation for unavailable native platforms. Remote CI is reviewer-owned unless assigned to the executor by the owner, approved issue or remote native verification. Executors never poll or wait for reviewer-owned CI.

### 5. Deliver

- Before confirmation, verify the [Verification workflow](.github/workflows/verification.yml) trigger and deadline for executor-owned CI. Block without an authorized trigger. Before each push or integration, publish and read back sanitized actual output or approved evidence references, confirm reviewer access and identify pending authorized remote native checks. Block on evidence failure. Add post-delivery evidence as available.
- Pass applicable pre-delivery checks before pushing, except authorized remote native checks; pass all pre-integration checks before integrating. Inspect the exact candidate diff. Commit and push only authorized changes. Omit attribution trailers and generated footers.
- Refresh the destination before each push or integration. Use the authorized base for a new branch. Inspect the complete outgoing range and cumulative diff. Require fast-forward and an unchanged destination; block on divergence or unrelated changes. Verify resulting remote branch, SHA and tree against the candidate.
- Verify executor-owned CI at the delivered SHA or matching native verification checkout tree. Wait within its deadline, or check once if none applies. Block on missing, inaccessible or timed-out required evidence. Pending reviewer-owned CI never blocks executor delivery.
- A required CI failure means FAILED. Report affected SHA and failure. Rollback, history rewrite, follow-up commits, PRs and additional workflow triggers require separate authorization.

### 6. Report and stop

- Finalize and read back the single attempt comment with the persisted ID. Record completion after readback. Resume unfinished handoff without repeating work. After interruption or timeout, search all issue comments for that ID, reconcile before edits, reuse its comment and create only after confirming absence. If identity or publication is uncertain, report incomplete handoff in-session without reposting.
- Verify issue, attempt ID, revision if any and status. Report the changed files, criterion-to-check mapping with exact commands and results, failure/skip reasons, gaps and blockers. For each push include branch, SHA, CI run URL or workflow reference and known status. Mark unverified reviewer-owned CI pending review. Give accessible sanitized evidence links. Local-only or inaccessible required evidence blocks delivery.
- Use the first matching status below. Stop the executor after reporting the issue, revision, verified report URL and blockers. Under a docs-only pilot, the coordinator continues the authorized verification and review loop.

| Status | Condition |
|---|---|
| FAILED | Implementation or required verification failed, including known required CI failure. |
| BLOCKED | A prerequisite, capability, executor-required check, authorized delivery or evidence handoff is unavailable or incomplete. |
| READY FOR REVIEW | Executor-required checks, authorized delivery and evidence handoff complete. Reviewer-owned CI may remain pending. |

Announce **JOB DONE: READY FOR REVIEW**, **JOB FAILED: FAILED** or **JOB BLOCKED: BLOCKED** as applicable.
The independent reviewer checks required CI for the submitted SHA, distinguishes inspected, reported and unavailable evidence, and resolves required gaps before recommending acceptance. Executors cannot approve their own work. Only the owner accepts a revision. Issue closure is separate.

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
- Keep production releases, website dispatch and automated agent dispatch inactive until explicitly authorized. A docs-only pilot approval authorizes dispatch only within that pilot.
- Cross-platform release requires verified native desktop evidence on Windows, Linux and macOS.
- Treat [legacy GitHub configuration](docs/legacy-github/README.md) and [walkthrough](docs/walkthrough.md) as read-only historical references.

## Instruction maintenance

- Update affected instructions and references in the same change as binding architecture, project boundary, execution rule or verification command changes.
- Verify changed paths and commands against authoritative sources. Replace obsolete rules instead of appending dated exceptions.
- Keep implementation history, task state and verification evidence in issue records or revision-linked artifacts.
- Keep specialized guidance in authoritative documentation with explicit pointers.
- Limit root instructions to 150 lines and 16 KiB across the launch path. Replace or relocate guidance before exceeding either limit.
