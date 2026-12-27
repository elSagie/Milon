# Contributing to Milon

Thanks for helping! Milon is a free, open-source project, and the most useful help often needs no code at all.

## Ways to help

* **Spread the word:** tell a friend, rate Milon in the Microsoft Store, star the repository.
* **Report a bug or suggest a feature:** open an [issue](https://github.com/elSagie/Milon/issues/new/choose). The
  self-test log (`%APPDATA%\Milon\selftest.log`, from `Milon.exe --selftest`) and `error.log` help a lot.
* **Review a UI translation:** see below. This is the most valuable help for users outside English and Hebrew.
* **Code:** fixes and improvements are welcome. For anything larger than a small fix, please open an issue first.

## Review a UI translation

Milon's menus, popup and settings are available in 21 languages. Except for English, they are machine translations
(Hebrew was corrected by hand), so they can sound odd or be wrong in places.

1. Open your language's file in [`i18n/`](i18n) (for example `i18n/es.json`). Each line is
   `"English text": "translation"`.
2. Fix any translation that is wrong, unnatural or too long. Keep placeholders such as `{0}` and `{1}`, and keep
   shortcut names (`Ctrl+F10`) as they are.
3. Open a pull request, or an issue with the corrections if you prefer. Mention that you're a native speaker.

Once a language has been reviewed, its `"reviewed"` flag is set to `true` and you're credited in the CHANGELOG.

## Building and testing

Requires the .NET 10 SDK on Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\Milon.exe --selftest --offline   # parser, UI layout and offline checks
.\build-installer.ps1                                          # MSI, as built by CI
```

* **UI strings** are written in English inside `L.T("…")` / `L.F("…", args)`. After adding or changing one, run
  `./i18n/Update-Strings.ps1 -Translate` (PowerShell 7) to update the catalog and the 20 translations.
* **Self-test:** add checks for new behavior to `SelfTest.cs`; CI runs the offline self-test on every push.
* **Style:** follow the surrounding code. Keep the app a single self-contained exe without extra NuGet packages.
* **macOS:** the Mac app lives in [`mac/`](mac/README.md) and shares the platform-neutral files (translation sources,
  language detection, converter, settings, UI strings) through `mac/Milon.Core`. Keep Windows-only code out of those
  files or behind `#if WINDOWS`; `dotnet run --project mac/Milon.Core.Tests` (any OS) and
  `dotnet build mac/tools/MacCompileCheck` (no Mac needed) catch most mistakes.

## Code of conduct

Be kind and constructive. Harassment or discrimination of any kind isn't tolerated.

## Code signing roles

Release installers are built by GitHub Actions from this repository and signed through SignPath (see
[Code signing policy](README.md#code-signing-policy)).

* **Committers and reviewers:** [@elSagie](https://github.com/elSagie). Changes from other contributors are reviewed
  before they are merged.
* **Approvers** (approve each signing request): [@elSagie](https://github.com/elSagie).
