# Linux headless test runbook

This runbook documents how to run the portable test suites for PDFPass 2 on
Linux without an interactive desktop, mirroring the `portable-tests` job in
[verification.yml](../.github/workflows/verification.yml). It was validated on
a clean headless Debian 13 (trixie) x86-64 container session.

## Prerequisites

- **.NET SDK:** run `dotnet --info` for normal SDK and runtime startup
  information. `global.json` currently pins the SDK to `10.0.404`
  (`rollForward: disable`, no prerelease). Because the SDK is pinned with
  `rollForward: disable`, a matching 10.0.404 SDK is required; an
  approximate SDK version fails restore and test with a version mismatch.
  Verify with:

  ```text
  dotnet --info
  ```

  Expected output includes `Version: 10.0.404` under the .NET SDK section,
  together with the runtime and OS details reported on startup.

- **ICU (Debian 13):** the .NET runtime requires International Components for
  Unicode for globalization. Debian 13 ships ICU 76, and .NET 10 needs it
  preinstalled. If it is missing, install it before running any command:

  ```text
  sudo apt-get update
  sudo apt-get install -y --no-install-recommends libicu76
  ```

  Verify that the runtime can see it, for example:

  ```text
  ldconfig -p | grep libicuuc
  ```

  Expected: a line such as `libicuuc.so.76 (libc6,x86-64) =>
  /lib/x86_64-linux-gnu/libicuuc.so.76`.

- No display, window manager, or secret service is required for the three
  portable suites. The Linux Secret Service credential checks from
  `verification.yml` are **not** part of this runbook; follow
  [native credential checks](native-credential-checks.md) for those.
- **Windows Sandbox verification is outside this runbook.** The Windows
  Sandbox desktop checks described in the repository instructions apply to
  Windows desktop UI and workflow changes; they cannot run on a Linux
  session and are not part of the Linux headless workflow documented here.

## Run the portable suites

Run all commands from the repository root. Each suite is restored in
locked mode and tested in Release without restore, exactly as in
`verification.yml`.

1. Restore and run the Core suite:

   ```text
   dotnet restore tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj --locked-mode
   dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-restore
   ```

2. Restore and run the Presentation suite:

   ```text
   dotnet restore tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj --locked-mode
   dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-restore
   ```

3. Restore and run the headless Avalonia host suite:

   ```text
   dotnet restore tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj --locked-mode
   dotnet test tests/PDFPass2.Avalonia.Tests/PDFPass2.Avalonia.Tests.csproj -c Release --no-restore
   ```

## Expected results

On a clean session each suite must end with a `Passed!` summary line and no
failed or errored tests. Reference output from the validated run:

```text
Passed!  - Failed:     0, Passed:    19, Skipped:     0, Total:    19, Duration:  1 s - PDFPass2.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    67, Skipped:     0, Total:    67, Duration:  3 s - PDFPass2.Presentation.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    19, Skipped:     0, Total:    19, Duration:  6 s - PDFPass2.Avalonia.Tests.dll (net10.0)
```

Any failure, restore error, or version mismatch means the session is not
suitable as a verification environment; fix the environment and rerun all
three suites from a clean state before reporting results.
