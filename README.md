# PDFPass 2

PDFPass 2 continues the original PDFPass desktop app (`PDFPass2.exe`) and CLI (`pdfpassc.exe`). Existing CLI commands still work, and PDFPass 2 stores its own preferences and owner password separately from PDFPass 1 (while importing legacy Registry settings from `HKCU\Software\PDFPASS` if present).

Downloads, documentation and support: **[https://pdfpass.app](https://pdfpass.app)**

## Windows installation

The installer sets up PDFPass 2 for your Windows account without administrator rights. You can choose a folder you can write to and register **Open in PDFPass 2** (localized to the installer language) in the PDF context menu and Windows **Open with** menu. Upgrades reuse the existing installation folder and replace the old shortcuts when the new shortcuts are installed.

If you installed an earlier version for all users, uninstall it before switching to the per-user installer. Removing that older installation may require administrator rights.

To use the portable ZIP, extract it to a folder of your choice. Run `register-context-menu.cmd` to add PDFPass 2 to the PDF context menu and Windows **Open with** menu for your account (pass an optional custom label as the first argument), or `unregister-context-menu.cmd` to remove it. Run `create-desktop-shortcut.cmd` to add a desktop shortcut.

## Command-line usage

`pdfpassc.exe` is included beside `PDFPass2.exe` in the portable ZIP and the installer. Run it from that directory or invoke it by its full path. It runs without opening a window or prompting for input.

```powershell
.\pdfpassc.exe --help
.\pdfpassc.exe --version
.\pdfpassc.exe lock -i "Original document.pdf" -o "Locked document.pdf" --owner-password "example-owner"
.\pdfpassc.exe unlock -i "Locked document.pdf" -o "Restored document.pdf" --password "example-owner"
.\pdfpassc.exe unlock --recovery -i "Locked document.pdf" -o "Recovered document.pdf"
.\pdfpassc.exe watermark -i "Original document.pdf" -o "Watermarked document.pdf" --text "Dôverné"
.\pdfpassc.exe lock -i "Original document.pdf" -o "Locked document.pdf" --user-password "example-user" --owner-password "example-owner" --watermark "Dôverné" --force
```

`lock` takes an unlocked input, uses AES-256 for the PDF and its metadata and grants no optional PDF permissions. Supply at least one password. A user password alone also serves as the owner password. An owner password alone lets readers open the PDF without a password, subject to the document's permissions. Standard `unlock` requires the owner password of a locked PDF. `unlock --recovery` uses the PDF's open password to write an unlocked copy. If the PDF opens without a password, omit the password options and leave `PDFPASSC_PASSWORD` unset. `watermark` takes an unlocked input and applies diagonal text to every page (`--opacity` sets opacity from `0` to `100`, default `20`, for `watermark` and `lock --watermark`).

Password flags can expose their values in shell history and process listings. For automation, prefer piping passwords to the standard-input options (one UTF-8 line per selected password; user first when supplying both to `lock`), or fall back to the environment variables below. Either flag overrides its matching environment variable, and combining a `-stdin` option with its matching value flag is an error. Watermark text and passwords for locking and standard unlocking must contain at least one non-whitespace character.

| Command | Standard-input option | Value flag | Environment variable |
| --- | --- | --- | --- |
| `lock` | `--user-password-stdin` | `--user-password` | `PDFPASSC_USER_PASSWORD` |
| `lock` | `--owner-password-stdin` | `--owner-password` | `PDFPASSC_OWNER_PASSWORD` |
| `unlock` | `--password-stdin` | `--password` | `PDFPASSC_PASSWORD` |

The output directory must already exist. Use distinct input and output paths. Add `--force` to replace an existing output file. On success the command prints the output path to stdout. Errors go to stderr. Exit codes are `0` for success, help, or version, `2` for invalid arguments, and `1` for PDF, password, or filesystem failures. See [CLI-README.md](CLI-README.md) for the full command-line reference.

## Desktop development

See the [desktop host integration guide](docs/desktop-host-integration.md) for presenter wiring, threading, settings persistence, and output safety.
For running the portable test suites on a headless Linux machine, see the [Linux headless test runbook](docs/linux-headless-test-runbook.md).
