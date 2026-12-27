# Milon for macOS

A native macOS menu-bar version of Milon, written in C# with .NET for macOS (AppKit). It shares the
platform-neutral code with the Windows app and adds its own Mac UI and system integration. **Status: preview,
not released yet.**

## Layout

| Folder | What |
|---|---|
| `Milon.Core/` | The shared core: links the platform-neutral files from the repository root (translation sources, language detection, converter, settings, UI strings). The Windows app compiles the same files directly, so it is unchanged. Windows-only members are behind `#if WINDOWS`. |
| `Milon.Mac/` | The Mac app: menu-bar icon, popup, converter, settings, shortcuts, text capture. |
| `Milon.Core.Tests/` | Offline tests of the core as the Mac app builds it, plus the Mac shortcut and word parsing. Runs on any OS. |
| `tools/MacCompileCheck/` | Type-checks `Milon.Mac` against the .NET for macOS reference assemblies, on any OS (no Mac or Xcode needed). |
| `build-mac.sh` | Builds `Milon.app` and `dist/Milon-<version>-mac.dmg` on a Mac. |

## Build

On a Mac with Xcode, the .NET 10 SDK and the macOS workload:

```bash
dotnet workload install macos
bash mac/build-mac.sh          # tests, universal Milon.app, ad-hoc signed .dmg in dist/
```

On Windows (or Linux), without a Mac:

```powershell
dotnet run --project mac/Milon.Core.Tests        # core tests
dotnet build mac/tools/MacCompileCheck           # type-check the Mac app
```

CI (`.github/workflows/mac.yml`) runs both on Windows and Linux on every push and pull request, and builds the
`.dmg` on a `macos-26` runner (artifact **Milon-mac**). When GitHub is short of Mac runners, the build job can fail
with "The job was not acquired by Runner of type hosted"; use **Re-run failed jobs** on the run's page.

### Signing and notarization

Without signing, the app is ad-hoc signed: it runs on the Mac that built it, but on other Macs Gatekeeper blocks it
until the user allows it in **System Settings → Privacy & Security**. For public releases you need an
[Apple Developer Program](https://developer.apple.com/programs/) membership:

```bash
export MILON_SIGN_IDENTITY="Developer ID Application: Your Name (TEAMID)"
xcrun notarytool store-credentials milon-notary --apple-id you@example.com --team-id TEAMID
export MILON_NOTARY_PROFILE=milon-notary
bash mac/build-mac.sh
```

The Mac App Store isn't an option: its sandbox doesn't allow reading text from other apps.

## How it works on a Mac

| | Windows | macOS |
|---|---|---|
| Icon | System tray | Menu bar (no Dock icon) |
| Translate / Thesaurus shortcut | Ctrl+F10 / Ctrl+F11 | **⌃⌥T / ⌃⌥S** (F-keys are media keys on most Macs) |
| Mouse shortcut | Ctrl+Right-click / Ctrl+Shift+Right-click | **⌥+Right-click / ⌥⇧+Right-click** (Ctrl+click is a right-click on a Mac) |
| Reading the text | UI Automation, then Ctrl+C, then OCR | Accessibility, then ⌘C (clipboard restored), then double-click + ⌘C for the mouse shortcut |
| Start automatically | Start with Windows | Open at login (`SMAppService`) |
| Secret (Azure key) | DPAPI | AES-GCM, key in the login Keychain |
| Data folder | `%APPDATA%\Milon` | `~/Library/Application Support/Milon` |

**Permission:** reading the selection and the mouse shortcuts need **Accessibility** access. Milon asks on first
launch; allow it in **System Settings → Privacy & Security → Accessibility**. Until then, the menu shows *Allow
Accessibility access…* and lookups can still be typed in.

## Not done yet

* Reading text from the screen (OCR, Apple Vision) when Accessibility finds none.
* Spelling suggestions from the macOS spell checker ("Did you mean" from Google works).
* Popup styles and right-to-left layout of the popup's controls (the results already read right to left).
* Mac-only UI strings aren't in `i18n/` yet, so they show in English; the strings shared with Windows are translated.
* A Homebrew cask, and adding the `.dmg` to the release workflow.
* The update check reads the same GitHub releases as Windows, so Mac and Windows versions must be released together.
