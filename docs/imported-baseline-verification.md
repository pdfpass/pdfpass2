# Imported build and test baseline

Issue #17 measures destination revision `07f9ba6eabcaecc759e869e48255a978e4251946` with the exact .NET SDK `10.0.404` from `global.json`. Results were recorded on 2026-12-06. The owner authorized skipping macOS verification for this issue on 2026-12-06.

The pinned source is [PDFPass at 659f3b9](https://github.com/pdfpass/PDFPass/commit/659f3b96dc276970e2ce394d131e8d30e2a78c38). The imported [CI reference](legacy-github/workflows/ci.yml) and the native credentials harness match the pinned source blobs. The reference runs Core and Presentation tests on Windows, Ubuntu and macOS, runs Linux Secret Service and macOS Keychain checks, and exercises the Windows test suite with a published CLI. This baseline used the CLI from the Release source build. Compared with the accepted import at `62c365bf7b03d5a9f5c5d890507f85ebfe71f1e1`, the only test-source change is CLI test discovery of the renamed `PDFPass2.sln`. The current Windows total matches [the owner-accepted import results](https://github.com/pdfpass/pdfpass2/issues/15#issuecomment-7461806859).

| Check | Windows x64, build 26300 | Ubuntu 24.04.4 x64, WSL 2 kernel 6.18.58.1 | macOS |
| --- | --- | --- | --- |
| Locked restore and Release build | Solution passed with zero warnings and errors on rerun | Core, Presentation and Credentials harness passed. CLI passed with the invocation option below. | N/A |
| Core | 18 passed, 1 Unix-only skip | 19 passed, including Unix output-mode coverage | N/A |
| Presentation | 67 passed | 67 passed | N/A |
| Windows suite | 66 passed, including CLI PDF operations, ACL and EFS coverage | Windows-specific | Windows-specific |
| CLI smoke | Help and version passed | Help and version passed | N/A |
| Native credentials | DPAPI round trip and independent-process verification passed | Secret Service round trip, unavailable service, locked collection and daemon restart persistence passed | N/A |

## Windows commands

Run from the repository root with `PDFPASSC_EXE` unset for the Windows suite.

```powershell
dotnet restore PDFPass2.sln --locked-mode
$env:NUGET_HTTP_CACHE_PATH = Join-Path (Get-Location) '../issue-17-nuget-http'
dotnet restore PDFPass2.sln --locked-mode --force
dotnet build PDFPass2.sln -c Release --no-restore
dotnet test tests/PDFPass.Tests/PDFPass.Tests.csproj -c Release --no-build --logger 'console;verbosity=normal'
$env:VSTEST_CONNECTION_TIMEOUT = '15'
dotnet test tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj -c Release --no-build --diag ../issue-17-vstest.log
dotnet test tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj -c Release --no-build --diag ../issue-17-presentation-vstest.log
dotnet src/PDFPass.Cli/bin/Release/net10.0/pdfpassc.dll --help
dotnet src/PDFPass.Cli/bin/Release/net10.0/pdfpassc.dll --version
```

The first sandboxed restore failed during MSBuild project evaluation with zero reported errors. Single-node restore (`-m:1`) succeeded but reported `NU1900` for vulnerability data access. The forced locked restore outside the sandbox with a fresh HTTP cache alongside the worktree and the subsequent Release build completed without warnings. Initial Windows test attempts had intermittent VSTest host connection timeouts. Separate invocations passed all three suites.

For DPAPI, use a fresh temporary directory and a random fixture identifier.

```powershell
$id = [guid]::NewGuid().ToString('N')
$fixture = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "pdfpass-native-$id")
$harness = 'tests/PDFPass.Credentials.NativeTests/bin/Release/net10.0/PDFPass.Credentials.NativeTests.dll'
dotnet $harness roundtrip $fixture.FullName $id
dotnet $harness verify $fixture.FullName $id
```

Both commands exited zero. The test directory was removed after verification.

## Ubuntu commands

Use a native Linux filesystem and the pinned SDK. The WSL run used a tracked-source copy on ext4 and checked the SDK archive against Microsoft's published SHA-512 hash.

```bash
dotnet restore tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj --locked-mode
dotnet test tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj --locked-mode
dotnet test tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj -c Release --no-restore

dotnet restore src/PDFPass.Cli/PDFPass.Cli.csproj --locked-mode -p:UseDefaultPublishRuntimeIdentifier=false
dotnet build src/PDFPass.Cli/PDFPass.Cli.csproj -c Release --no-restore -p:UseDefaultPublishRuntimeIdentifier=false
dotnet src/PDFPass.Cli/bin/Release/net10.0/pdfpassc.dll --help
dotnet src/PDFPass.Cli/bin/Release/net10.0/pdfpassc.dll --version

dotnet restore tests/PDFPass.Credentials.NativeTests/PDFPass.Credentials.NativeTests.csproj --locked-mode
dotnet build tests/PDFPass.Credentials.NativeTests/PDFPass.Credentials.NativeTests.csproj -c Release --no-restore
bash tests/PDFPass.Credentials.NativeTests/linux.sh
```

A plain Linux CLI locked restore reports `NU1004`. Under SDK 10.0.404, the imported single-file setting adds `linux-x64` to the evaluated runtime identifiers, while the tracked lockfile lists `win-x64`. Setting `UseDefaultPublishRuntimeIdentifier=false` for the framework-dependent smoke build leaves `win-x64` as the sole evaluated restore RID and retains the locked ILLink dependency. Windows and Ubuntu both reported CLI version `2026.40.0.0`.

The Secret Service harness used a private D-Bus session and temporary profile. The run used the installed `dbus-daemon` and `gdbus`, with GNOME Keyring 46.1 and its required shared libraries extracted from Ubuntu packages into a temporary directory. The daemon's bin and library paths were supplied to the harness for that invocation.
