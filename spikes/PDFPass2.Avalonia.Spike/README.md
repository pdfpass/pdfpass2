# PDFPass 2 Avalonia feasibility spike

Issue [#19](https://github.com/pdfpass/pdfpass2/issues/19) uses a standalone `net10.0` desktop project with no references to PDFPass 2 production projects. The pinned SDK is **10.0.404**. The stable version on NuGet at verification time was **12.2.1** for `Avalonia.Desktop` and `Avalonia.Themes.Fluent`. Both are pinned exactly and resolve `Avalonia` 12.2.1. The published packages include `net10.0` assets. [Avalonia release](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.2.1) · [Desktop package](https://www.nuget.org/packages/Avalonia.Desktop/12.2.1) · [Fluent package](https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.1)

## Restore, build, and publish

From the repository root, confirm `dotnet --version` reports `10.0.404`. Use the portable lockfile on Windows, Linux, and macOS. The framework-dependent publish requires a local .NET 10 runtime and can be launched with `dotnet spikes/PDFPass2.Avalonia.Spike/bin/Release/net10.0/publish/PDFPass2.Avalonia.Spike.dll` from the repository root.

```text
dotnet restore spikes/PDFPass2.Avalonia.Spike/PDFPass2.Avalonia.Spike.csproj --locked-mode
dotnet build spikes/PDFPass2.Avalonia.Spike/PDFPass2.Avalonia.Spike.csproj -c Release --no-restore
dotnet publish spikes/PDFPass2.Avalonia.Spike/PDFPass2.Avalonia.Spike.csproj -c Release --no-restore --no-self-contained
```

The Windows x64 self-contained publish uses a separate lockfile so the portable restore can run without a runtime identifier. Restore again when switching between these two configurations.

```powershell
$spike = 'spikes/PDFPass2.Avalonia.Spike/PDFPass2.Avalonia.Spike.csproj'
dotnet restore $spike --locked-mode -r win-x64 -p:SelfContained=true -p:NuGetLockFilePath=packages.win-x64.lock.json
dotnet publish $spike -c Release -r win-x64 --self-contained --no-restore
```

Keep the Windows publish directory together. Its toolkit native libraries are `av_libglesv2.dll` (ANGLE), `libSkiaSharp.dll` (Skia), and `libHarfBuzzSharp.dll` (HarfBuzz). The output also includes the Skia and HarfBuzz debugging symbols and the self-contained .NET runtime files.

## Native smoke test

Launch `PDFPass2.Avalonia.Spike.exe` from `spikes/PDFPass2.Avalonia.Spike/bin/Release/net10.0/win-x64/publish` in an interactive Windows x64 session. For Linux and macOS, launch the portable publication in the native desktop session.

1. Click **Show owner-modal dialog**. The owner shows **Waiting for dialog to close.** Attempt to open the picker from the owner while the modal is open. The modal should retain control. Click **Complete** and verify the owner shows **Dialog completed.** Repeat using the modal's close button and check for **Dialog dismissed.**
2. Click **Open native file picker**. Select a harmless existing local file, such as `PDFPass2.Avalonia.Spike.runtimeconfig.json` from the published folder. Verify **Local path:** is followed by the full path of the selected file. Reopen the picker, cancel, and check **Selection canceled.**
3. Close the main window.

The spike uses Avalonia's owner-modal task and platform storage provider. It displays the selected path without opening or editing the file. [Window ownership and completion](https://docs.avaloniaui.net/docs/how-to/window-how-to) · [Storage provider](https://docs.avaloniaui.net/docs/services/storage/storage-provider)

## Windows compatibility

Avalonia lists Windows 11 24H2 (build 26100) as Tier 1. Its Tier 2 table starts at Windows 11 22H2 (build 22621) and Windows 10 22H2 x64 (build 19045). Earlier releases are in commercial-only Tier 3. Microsoft's .NET 10 support matrix also applies and depends on the Windows edition. The legacy installer allows build **14393** (`MinVersion=10.0.14393`). Compatibility at that floor, other Windows builds, and Windows Arm64 remains unverified. [Avalonia supported platforms](https://docs.avaloniaui.net/docs/supported-platforms) · [.NET 10 supported operating systems](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md#windows) · [Legacy installer configuration](../../pdfpass2-inno.iss)

## Verification record

On Windows 11 Pro x64 26H2 (build 26300.10075) with SDK 10.0.404, portable locked restore, Release build and portable publish passed. Windows x64 self-contained locked restore and publish passed, and the published native DLLs listed above were present.

The production solution also passed locked restore and Release build with no warnings. The Windows host and CLI suite passed 66 tests, Core passed 18 with one Unix-only skip, and Presentation passed 67. VSTest intermittently timed out connecting to the test host. The successful retries ran each suite separately with diagnostic logging.

```powershell
dotnet restore PDFPass2.sln --locked-mode -m:1
dotnet build PDFPass2.sln -c Release --no-restore -m:1
dotnet test tests/PDFPass2.Tests/PDFPass2.Tests.csproj -c Release --no-build --diag "$env:TEMP/PDFPass2.Tests.log"
dotnet test tests/PDFPass2.Core.Tests/PDFPass2.Core.Tests.csproj -c Release --no-build --diag "$env:TEMP/PDFPass2.Core.Tests.log"
dotnet test tests/PDFPass2.Presentation.Tests/PDFPass2.Presentation.Tests.csproj -c Release --no-build --diag "$env:TEMP/PDFPass2.Presentation.Tests.log"
```

The self-contained Windows x64 publication launched in a fresh Windows Sandbox guest (Windows 11 24H2, build 26100.10075, x64). WinApp CLI 0.8.0 deployed and ran the existing publish output with this command from the repository root.

```powershell
$spike = 'spikes/PDFPass2.Avalonia.Spike/PDFPass2.Avalonia.Spike.csproj'
$publish = (Resolve-Path 'spikes/PDFPass2.Avalonia.Spike/bin/Release/net10.0/win-x64/publish').Path
winapp run $spike -c Release -r win-x64 --no-build --no-restore -p WindowsPackageType=None `
  -p SelfContained=true -p "OutputPath=$publish" -p AppendTargetFrameworkToOutputPath=false `
  -p AppendRuntimeIdentifierToOutputPath=false --on sandbox --detach --json
```

- The modal's native owner handle matched the main window. A simulated mouse click on the owner's exposed picker button left the modal in front, with the owner still showing **Waiting for dialog to close.** and **Picker ready.** Clicking **Complete** produced **Dialog completed.** Closing a second modal from its title bar produced **Dialog dismissed.** The accessibility provider still exposed the owner button as enabled during the modal, so the modality check used mouse input and observed the resulting window and status.
- The picker opened a native Windows dialog (window class `#32770`) owned by the main window. Selecting the deployed `PDFPass2.Avalonia.Spike.runtimeconfig.json` returned its full guest `C:\WinApp\deployments\…` path. Reopening and canceling returned **Selection canceled.**
- The spike and fresh Sandbox were left open for manual testing. The initial WinApp attach error occurred in the prior Sandbox, which was closed at the owner's request before this run.
