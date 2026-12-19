# PDFPass 2 desktop host integration

Compose one `MainPresenter` per main window with its own view, dialogs, model, and settings state. Load ordinary preferences into a `SettingsState` through `ISettingsStore` and load the owner password independently through `ISecretStore`. Share that state instance with the presenter and preferences UI. Apply the startup paths, passwords, and immediate-run flag before awaiting `InitializeAsync`. WinForms composes these dependencies in `Program` and starts the presenter from the form's Load event.

Pass the owning host's `SettingsState` to `MainPresenter` and to `PdfFileProcessor` when using the synchronous processor. Each processor reads lock options from its supplied state when locking starts. For local PDFs, construct `PdfUtils` with `PdfFileSystem` from `PDFPass2.Infrastructure`. Wrap it in `DesktopPdfOperations` for the presenter and pass it directly to the synchronous processor. The CLI composes the same filesystem adapter.

Create a `LocalizationService` from the saved language when composing a desktop host. Inject that instance into the main form, dialogs, presenter, and any synchronous file processor used by that host. Use its `Strings` accessor for typed RESX lookups and `GetFormattedString` for culture-aware formatting. Pass its `Culture` explicitly when applying other culture-sensitive operations such as heading casing.

| Contract | Responsibility |
| --- | --- |
| `IMainView` | Read or update input fields and mode, show status, disable workflow controls while busy, and close the window when requested. |
| `IMainDialogs` | Show host-owned dialogs. Complete the task when the dialog closes. Warnings and overwrite prompts return true for Yes. Password prompts return null on cancellation and honor `allowPasswordReveal`. A saved settings dialog updates the shared settings instance before returning. |
| `IOutputShell` | Launch commands, open output, and reveal output in the host's file manager. In the three-argument `RunCommand` overload, preserve the configured argument string and append the supplied output path as one argument using the host's syntax. WinForms quotes the appended path. The default overload implementation preserves the previous raw concatenation for existing adapters. The presenter awaits `RevealFileAsync`; the default implementation calls the existing synchronous adapter method. WinForms resolves the shell item on a worker and asks Windows Explorer to select it on the UI thread. |
| `ISettingsStore` | Load and save ordinary preferences. `JsonSettingsStore` persists a versioned `SettingsPreferences` snapshot. The preferences dialog merges edited fields into the latest snapshot, and language changes remain a separate update. |
| `ISecretStore` | Read a host-protected owner password and support atomic read-modify-write. Return null for a missing password and surface access or protection errors to the caller. `PDFPass2.Credentials` provides the native desktop adapters. |
| `IPdfOperations` | Provide synchronous local-path validation, inspection, password checks, and PDF writes. `DesktopPdfOperations` uses Core for PDF work and the injected filesystem adapter for path equivalence and publication. Tests can pass a fake adapter to control results, timing, and failures. |

## Persistence and migration

WinForms stores `settings.json` under `LocalApplicationData/PDFPass2`. Its schema uses `schema_version` and a typed `preferences` object with the existing preference names. The JSON file contains ordinary preferences only. The store writes and flushes a temporary file in the same directory, then replaces the destination under a cross-process file lock. Missing, invalid, or inaccessible JSON loads defaults. An explicit save can repair invalid JSON. A file with an unsupported schema version is preserved.

The `lock_algorithm` and `lock_metadata` properties use the existing `encryption_type` and `encrypt_metadata` keys in JSON and during Registry migration. `PDFPass2.Preferences.LockAlgorithm` defines the persisted algorithm values. RC4-128 is 1, AES-128 is 2, and AES-256 is 3.

The Windows secret adapter stores the owner password in `owner-password.bin` under the same directory, protected with current-user DPAPI. The adapter serializes password updates independently of preferences. A missing or empty password gets a generated default after migration. If secure storage is unavailable, the host can continue with ordinary preferences and credentials supplied for the current operation.

WinForms checks for the legacy `HKCU\Software\PDFPASS` key only until `settings.json.migrated` records migration completion. The initial check enumerates the parent key, so a fresh profile never opens or creates the application key. Migration imports and verifies ordinary preferences, then transfers and verifies the owner password in the secure store. If the initial Registry read fails, a retry imports the legacy values for fields the user has left untouched. If password transfer fails after preference import, a retry preserves the current JSON preferences and any password already stored in the destination. Legacy Registry values remain intact, including older plaintext Registry values. No Registry writes occur during migration.

New desktop hosts can compose `SecretStores.ForCurrentUser()` and await `SettingsState.TryLoadOwnerPasswordAsync` and `TrySaveOwnerPasswordAsync` on the UI thread. These methods run the store calls on a worker and preserve the in-memory value if the store is unavailable. The host can still load ordinary settings and accept a password for an individual operation.

On macOS, the adapter uses the default Keychain through Apple's Security.framework. On Linux, the adapter uses the persistent default collection of the session's Secret Service through Tmds.DBus.Protocol and requires an encrypted session. Both use a credential scoped to `com.pdfpass.PDFPass2` and an empty per-user lock file to serialize updates across processes. They report a missing, locked, or inaccessible native store without requesting an unlock prompt or writing the password to a file. The JSON format is shared across hosts. Each operating system keeps its credentials in its own native store.

Run the [native credential checks](native-credential-checks.md) on each operating system.

## Threading and window lifetime

Call and await presenter methods on the owning UI thread with the host's UI synchronization context active. The presenter captures paths, passwords, watermark inputs, and settings before asynchronous decisions. It uses worker threads for filesystem checks, PDF inspection, password verification, locking, unlocking, and recovery. Worker adapters receive operation data and must avoid accessing the UI or live host settings. View, dialog, and shell callbacks resume on the calling UI context. Headless adapters can use the same workflows with thread-agnostic test doubles.

The presenter accepts one workflow at a time per window, from initialization, input inspection or validation through dialogs, writing, and post-processing. Calls made while busy complete without starting another workflow. The host should disable commands and path editing while busy and report input changes after a user selection, excluding presenter-driven text updates. `SetBusy` is an optional view callback for existing adapters. WinForms also rejects drag-and-drop and ordinary close requests while busy. Keep the view and its dispatcher alive until the workflow finishes. A configured close-after action runs after the final busy-state update, so the host can dispose the window in `Close`. PDF writes run to completion once started, allowing Infrastructure to publish or clean up the staged output.

The Avalonia development window uses `MainViewModel` as its data context and `IMainView` adapter. It stores path, password, watermark, startup, status, busy, and input-lock state in memory and raises `PropertyChanged` only for changed values. The sample controls are disabled while busy; presenter-driven field updates remain allowed. `Close` requests window closure only while idle, and the window cancels ordinary close attempts while busy.

Expected filesystem and PDF errors go through the existing dialogs and skip success actions. After a successful write, the presenter reports completion and runs the configured command, open, reveal, and close actions in order. A shell failure is reported and later configured actions still run. The caller should observe the returned task for any adapter failure that escapes workflow error handling. The busy flag is released in a finally block.

## Avalonia development-only commands (#24)

By default each window creates its own in-memory `SettingsState` and English `LocalizationService`. The opt-in development profile described below can load and save ordinary settings and an isolated owner password. The host does not migrate preferences or accept PDF startup input.

| Development action | WinForms behavior reused | Verification |
| --- | --- | --- |
| Open the window | The WinForms Load handler awaits `InitializeAsync` after loading preferences. Avalonia awaits the same entry point with empty input and isolated defaults (no lock-on-start or default owner password). | The headless integration test checks the blank initial state. |
| Inspect either simulated sample | WinForms input Browse sets the chosen input and awaits `InputFileChangedAsync`. Avalonia uses only two fixed fixture names; the presenter returns the mode and localized output suggestion. | `MainPresenterTests.InputFileChangedAsync_ReplacesSuggestionsAndPreservesCustomOutput` and the localized suffix tests cover the shared behavior. The headless integration test exercises both buttons, the visible suggestions, and busy/reentrant behavior. |

On Windows Sandbox (Windows 11 x64, build 26100), WinApp CLI 0.8.0 launched a self-contained Release build. UI Automation verified that the unlocked sample showed `Locked: False` and `sample-locked.pdf`, then the locked sample showed `Locked: True` and `sample-unlocked.pdf`. Title-bar Close dismissed the window, and the guest process was no longer running.

The default simulated PDF adapter does not read or write files. The separate development inspection mode below enables native and typed local path interactions without writing. Neither of those modes exposes lock/unlock/recovery, drop, startup inputs, or output shell actions. Real local locking, standard unlocking and recovery require the separate explicit opt-in described under #37–#39.

Before enabling production commands, accept WinForms workflow and shortcut parity; settle when typed paths are committed, how relative and nonlocal paths are handled, and when generated suggestions can replace user-edited output. Agree on input/output ownership, explicit overwrite and safe publication, and platform-specific output shell policy. Verify preference and migration compatibility and run the existing isolated native credential checks on each supported platform. The fixture preview is not evidence that these production prerequisites are met.

## Avalonia information and error dialogs (#25)

The host implements `IMainDialogs.ShowInfoAsync` and `ShowErrorAsync` as owner-modal notices. As in WinForms, the status is set to `statusMessage ?? message` before the notice opens; the dialog body always shows `message`. The host's shared localization provides the title and OK label. OK, Enter, Escape, and title-bar Close all dismiss the notice and complete the returned task. Safe preview buttons exercise these paths without calling PDF operations.

On Windows Sandbox (Windows 11 x64, build 26100), WinApp CLI 0.8.0 verified both previews on a self-contained Release build. Each notice had the main window as its owner and displayed the message in both the dialog and the owner's status. Escape dismissed Information; OK dismissed Error. The native owner was disabled while Error was open and re-enabled on dismissal. Closing the main window then stopped the guest app.

## Avalonia warning and overwrite confirmations (#26)

Warnings use localized **Yes** / **No**; overwrite uses the existing **Replace** / **Cancel** labels. Only the affirmative button approves. The negative action has initial focus and is the default, so Enter from initial focus, Escape, and title-bar Close decline. Both confirmation methods await an owner-modal dialog and leave the status unchanged. The preview buttons never operate on real PDFs.

The headless lifecycle test runs the real presenter and PDF adapter against temporary PDFs. It verifies that the presenter stays busy without writing while either dialog is open, that all dismissal paths preserve the destination, and that affirmative completion creates or replaces the output with a locked PDF. The development host still uses its simulated PDF adapter.

On Windows Sandbox, WinApp CLI 0.8.0 verified both owned previews on a self-contained Release build. Each opened with the negative button focused and closed via either button, Enter, Escape, or title-bar Close. The main window ignored a sample-button click during the overwrite prompt and accepted it after dismissal. Closing the main window exited the app without stopping Sandbox.

## Avalonia password prompt (#27)

`PromptForPasswordAsync` opens an owned modal with the supplied title and prompt. The password field is focused and masked on open. The localized Show/Hide control is available only when explicitly allowed. Enter from the field or the confirm button returns the input unchanged, including an empty string; Cancel, Escape, and title-bar Close return `null`. The prompt leaves the main status unchanged, clears the input on close, and does not log or persist the password.

`HostLifecycleTests` exercises the adapter directly, including both reveal policies and the dismissal paths. The password prompt does not enable real PDF commands or credential storage.

## Avalonia ordinary preferences (#31)

The development window routes Settings through `MainPresenter` and shares its in-memory `SettingsState` with the owned modal. The dialog opens with the current algorithm, metadata and permission flags, password confirmation, post-lock flags, and program path and arguments. The controls hold a separate draft until Save. If running a program is enabled, Save requires an existing file; otherwise the dialog stays open and focuses the path field. Cancel, Escape, and title-bar Close leave the state unchanged. The presenter refreshes the main view after the dialog closes.

The settings dialog does not edit language or owner-password preferences, browse for an executable, execute the configured program, or enable any post-lock actions.

### Isolated JSON profiles (#32)

Pass `--development-profile` and a test name (1–48 ASCII letters, digits, hyphens, or underscores) when launching the Avalonia executable. For example:

```text
dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build -- --development-profile settings-smoke
```

The same name under the same system temporary directory reuses `<system temp>/PDFPass2-Avalonia-Development/profile-settings-smoke/settings.json`. Use synthetic data; the OS may clean the temporary directory. Omit the option to return to the default in-memory fixture. Neither mode opens the live WinForms preferences, migration marker, or credentials.

The isolated profile loads existing JSON preferences before presenter startup and selects the startup language from that snapshot. A valid Save merges just the edited fields into the latest file and applies the committed snapshot to the shared state. Language changes made by another process are reflected in localization on restart. Missing, corrupt, or unsupported files load existing schema defaults; explicit Save can repair corrupt JSON but cannot overwrite an unsupported schema. An unsuccessful save leaves the draft open for correction or retry. No Registry migration occurs.

### Isolated owner-password preferences (#33)

Only `--development-profile` enables native credentials. Windows DPAPI protects `owner-password.bin` inside the profile. On macOS and Linux, Keychain and Secret Service use the reserved `com.pdfpass.PDFPass2.AvaloniaDevelopment.` namespace plus a hash of the profile directory, with a lock file inside the profile. Native Unix items can outlive temporary profile files; use synthetic data only. No mode opens production credentials, preferences, or migration markers.

The host awaits the isolated credential read before initializing the presenter. A missing credential stays missing with an empty in-memory value; an inaccessible store produces a localized notice. The settings dialog masks the password unless explicitly revealed, and only valid Save can commit a changed password (including an explicitly cleared value). The automatic-use checkbox is an ordinary JSON preference. The shared presenter state receives the committed password without storing it in JSON.

If the credential write fails, ordinary preferences are not saved and the dialog retains the draft. If the credential succeeds but JSON fails, the dialog reports the partial save; retrying with the same password does not rewrite the credential. Cancel discards uncommitted edits, not changes already saved to a native store. Production-profile activation and migration, PDF writing, and native release gates remain separate.

## Avalonia local PDF inspection (#35)

Start the development host with `--inspect-local-pdf` to use its owner-associated, single-file native picker instead of the simulated sample buttons:

```text
dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build -- --inspect-local-pdf
```

Settings are in memory unless `--development-profile <name>` follows `--inspect-local-pdf`. This uses the same isolated development preferences and credentials described above. Neither mode accepts a startup PDF path or touches production state.

### Editable local paths (#36)

Unlike WinForms, typing in the Avalonia inspection host only changes a draft. Enter in the field or its Apply button commits it; Escape in the field restores the committed text. Browse and Apply use one input inspection path. The host captures the current directory once when the command begins, resolves local relative paths to absolute paths for the presenter, and shows the typed input text separately from the resolved path. Nonlocal storage selections, UNC and mapped network drives on Windows, and typed URIs are rejected rather than fetched. Cancellation preserves both the committed state and any draft. A rejected native selection reports an error without committing it. A failed typed commit or an unreadable PDF removes the success indication and clears an automatic proposal, but retains any custom proposal. The committed input text remains visible alongside the error, even when the presenter clears the unusable path.

Destination browsing uses the owning window’s native **folder** picker. It does not use a save-file picker, whose no-create/no-overwrite behavior is not guaranteed across providers. Selecting a local folder combines it with the current filename if valid; otherwise it fills in a folder prefix and leaves the proposal uncommitted until a filename is applied. You can also type or edit the full path. A destination is only a proposal: the host does not create, truncate, reserve or approve overwriting a file and makes no claim that the path is writable. Future write workflows must independently enforce path equivalence, overwrite authorization and safe publication.

The presenter replaces an untouched automatic proposal or a proposal equal to the new input, preserves a custom destination, and generates the localized name for **Use suggested output** without reinspection. Presenter changes to the proposal never discard an unrelated draft. Both pickers, typed commits, inspection and settings run under the same UI-context guard. Controls are disabled and ordinary closure is prevented until the operation and any owned dialog finish.

The host uses `DesktopPdfOperations` with `PdfUtils` and `PdfFileSystem` for inspection. The development adapter still refuses PDF writes, password validation, and shell operations. A suggestion does not create or overwrite a file. This is not production activation: native picker behavior on Linux and macOS, production credential and preference migration, real writing and shell workflows, and the native release gates remain separate.

## Avalonia development locking (#37)

Start the isolated host with `--lock-local-pdf` instead of `--inspect-local-pdf`:

```text
dotnet run --project src/PDFPass2.Avalonia/PDFPass2.Avalonia.csproj -c Release --no-build -- --lock-local-pdf
```

Append `--development-profile <name>` to use isolated development settings and native credentials; otherwise state stays in memory. Do not pass startup paths or passwords. Simulated and inspection-only launches retain their read-only behavior.

Lock is available only after successfully inspecting an unlocked local PDF and committing a proposed output (which can be the automatic suggestion). Unapplied edits to either path disable Lock. The host checks the inspected source bytes before starting the workflow, and Core checks the same open source used for stamping before staging and again before publication. When the source changes, reapply its path or select the file again. The existing presenter owns validation, affirmative overwrite, password warnings and confirmations. The shared writer stages beside the destination and will not replace a destination that appeared after an absent-file check.

Reading and owner password inputs start masked and can be revealed individually. Generate and Default use the existing presenter; automatic use initializes the operation's owner field after loading isolated preferences. Explicit per-operation edits never save the default. Lock uses the configured algorithm, metadata and permissions, and keeps the window busy through validation, dialogs, writing and success notification. Run, open, reveal and automatic close are suppressed before execution without changing saved preferences. Standard unlocking and recovery were added to this mode by #38 and #39 below. Watermarking, shell integration, startup execution, production settings/credentials, migration and cross-platform native release gates remain outside this mode.

## Avalonia development standard unlocking (#38)

The same `--lock-local-pdf` opt-in also performs standard unlocking; there is no separate switch. The committed, successfully inspected state selects the only available write action: an unlocked source offers **Lock** and a locked source, with or without an open password, offers **Unlock**. Both need a committed output as well. An unapplied draft, a missing or unreadable file, or a source whose bytes changed since inspection disables both. Simulated and inspection-only launches keep refusing writes and password validation.

In the unlocking state the owner-password field with Default, and Generate, are hidden. The single masked password field is the existing `IMainView.UserPassword`: the supplied password is the only one validated, it is never stored, and the configured default owner password is neither changed nor tried. Reapplying or switching an inspected locked input, or crossing between Lock and Unlock, clears and remasks the operation password; a retry against the same inspection can reuse it. A notice states that standard unlocking requires a password that grants full permissions, typically the owner password. Standard remains the default and binds to `MainPresenter.UnlockAsync(recovery: false)` on the owning UI context.

The host checks the inspected bytes before starting the workflow and again on the reader used to validate the password and permissions after overwrite confirmation. A mismatch invalidates the inspection and reports a localized source-changed error. `DesktopPdfOperations.UnlockStandard` passes the inspected fingerprint to `PdfUtils.WriteUnlockedPdf`, which verifies it before staging and again before publication. The existing presenter keeps the distinction between an incorrect password, a valid reading password without full permissions and a successful write; neither rejected case publishes an output. The opted-in Unix filesystem checks file identity before staging and again before publication and uses the resolved destination parent for both staging and publication. A destination path that would change when trimmed by the presenter is rejected at commit. Affirmative overwrite, sibling staging, atomic publication and failure cleanup remain shared locking contracts.

The window stays busy through validation, dialogs, writing and the completion status; commands, path, password and settings edits and ordinary closure are refused until the operation ends, and completion is reported only after publication. Run, open, reveal and automatic close are suppressed exactly as in #37 without changing saved preferences.

### Verification status

The headless `HostLifecycleTests` run `LocalPdfUnlockingChecks` against the real window, command, adapter, presenter and Core with generated encrypted PDFs and synthetic passwords. They cover a full-permission unlock with independent reopening of the unencrypted result, empty, incorrect and restricted reading passwords, both locked lock statuses, cancellation and approval of overwrite, an equivalent source/destination path, a destination created after the absent-file check, write failure cleanup, source replacement before and during the workflow, busy reentry and refused closure, switching between locked and unlocked inputs, post-action suppression, and unchanged source bytes, preferences and credential store.

**The Windows Sandbox end-to-end check for #38 is deferred to milestone/pre-release QA under the authorized cloud batch (PROD-BATCH-F-001). It has not been performed, and the Linux headless tests and CI do not verify native interactive unlocking, its dialogs or idle process exit on Windows.**

## Avalonia development recovery (#39)

In `--lock-local-pdf`, a successfully inspected locked input offers **Standard** and **Recovery**. Standard is the default for each inspection. Recovery explains that it removes passwords and restrictions on the separate copy, is for authorized documents only, and preserves the original. Selecting either mode alone never writes; the user must select **Recover** to invoke `MainPresenter.UnlockAsync(recovery: true)`. A failed Standard attempt never falls back to Recovery.

The same masked operation field supplies the open password, and mode changes clear and remask it. Recovery accepts empty input only when the inspected document opens without a password. An incorrect open password does not publish an output; no stored password is tried. Both modes verify the inspected fingerprint during credential validation and use it in the shared writer. Recovery reuses the existing Core recovery path with the same staging, overwrite, path separation and source checks as Standard. Simulated and inspection-only launches still reject password validation and writes.

The headless host checks exercise mode selection, credential outcomes including empty-open-password fixtures, original and destination preservation, independent output reopening, source replacement during overwrite confirmation, busy reentry, idle closure and post-action suppression. Native Windows Sandbox verification is tracked with the exact candidate on [issue #39](https://github.com/pdfpass/pdfpass2/issues/39). Production settings and migration, later shell workflows and cross-platform native release gates are not established by this feature.

## Language switching

Each localization instance owns its selected culture. The service passes that culture to RESX lookup and formatting, including on background threads. It leaves the calling thread's culture and UI culture alone. Lookups can run concurrently, and a formatted lookup uses the same culture for the template and its arguments.

Call `SetLanguage` on the owning UI thread in WinForms. An actual language change synchronously raises that instance's `LanguageChanged` event. Views that subscribe refresh from the current strings and unsubscribe on disposal. A host that switches language off the UI thread must dispatch view updates to the owning thread. Future automatically suggested filenames use the selected language. Existing output field text is preserved when the language changes.

## Output safety

- The presenter carries the captured destination and its overwrite decision into Core. An output that appears after the absent-file check is preserved. Approval for an existing output applies to the destination path. Core checks path equivalence and validates the input before asking Infrastructure to create a sibling staging file. Infrastructure applies the destination's Windows ACL and EFS settings or Unix permission bits at staging creation and publishes only after the PDF closes successfully. Custom PDF adapters must enforce the same overwrite contract at write time. See the [output safety audit](engineering-hardening-audit.md).
- Desktop workflows use local filesystem paths and existing localized filename suggestions. Each accepted workflow captures the process working directory once. Relative input and output paths resolve against that directory, including during startup inspection followed by immediate locking. PDF adapters and output shell callbacks receive the resolved absolute paths. The view keeps its existing path text and localized suggestions. The presenter serializes each window's workflow, while the filesystem and Core govern separate windows or processes targeting the same path.

Presentation targets portable .NET and depends on Core. Toolkit controls, native dialogs, clipboard access, shell launching, and password protection live in host adapters.
