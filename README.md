# Milon

**English** · [العربية](README/README.ar.md) · [বাংলা](README/README.bn.md) · [Deutsch](README/README.de.md) · [Español](README/README.es.md) · [Français](README/README.fr.md) · [עברית](README/README.he.md) · [हिन्दी](README/README.hi.md) · [Bahasa Indonesia](README/README.id.md) · [Italiano](README/README.it.md) · [日本語](README/README.ja.md) · [한국어](README/README.ko.md) · [मराठी](README/README.mr.md) · [Português](README/README.pt.md) · [Русский](README/README.ru.md) · [தமிழ்](README/README.ta.md) · [తెలుగు](README/README.te.md) · [Türkçe](README/README.tr.md) · [اردو](README/README.ur.md) · [Tiếng Việt](README/README.vi.md) · [简体中文](README/README.zh-CN.md)

**Milon** (Hebrew for "dictionary") is a small Windows tray utility. It translates between **any two languages** on
click, shows a **thesaurus** and **converts** prices and measurements like Windows Calculator. Its UI is available in
21 languages.

Current version: **2.2.2** (see [CHANGELOG](CHANGELOG.md)) · Website: <https://elsagie.github.io/Milon/>

<img src="design/snapshots/Bridge-light-translate.png" alt="Milon popup: 'happy' translated to Hebrew, Bridge style" width="440">

## Install

Milon is free. Pick whichever way you like:

| Way | How | Updates |
|---|---|---|
| **Microsoft Store** | Search for *Milon* in the Store (link on the [website](https://elsagie.github.io/Milon/#download) once it's listed) | Automatic |
| **winget** | `winget install EliSagie.Milon` (once the package is published) | `winget upgrade EliSagie.Milon` |
| **Installer** | Download **Milon-x.y-x64.msi** (or **-arm64.msi** for Windows on ARM PCs) from [Releases](../../releases) and run it | Milon tells you when a new version is out |

* **No admin or .NET needed:** the MSI installs for the current user into `%LocalAppData%\Programs\Milon`, with a Start menu shortcut.
* **SmartScreen:** until the installers are signed (see [Code signing policy](#code-signing-policy)), Windows SmartScreen
  may warn about a new download. Choose **More info → Run anyway**. The Store and winget versions don't show this warning.
* **Checksums:** every release lists the installers' SHA256 hashes in `SHA256SUMS.txt`.
* **New versions:** the MSI version checks GitHub once a day and shows a tray notice when a new release is out (turn it off in
  **Settings → Behavior & converter**, or use **Check for updates…** in the tray menu). Nothing is downloaded automatically.
* **Uninstall:** use **Settings → Apps → Installed apps → Milon**. This also removes the *Start with Windows* entry.

### Requirements

* **Windows:** Windows 10 version 1809 or later, or Windows 11, on an x64 or ARM64 PC.
* **.NET:** nothing to install. The installers and the Store version include the .NET 10 runtime. Only building from source needs the .NET 10 SDK.
* **Internet connection:** for translations, synonyms and exchange rates. The converter also works offline, with the last downloaded rates.
* **Optional:** reading text from the screen (OCR) and spelling suggestions use Windows' built-in support for the languages added in Windows' language settings.

## Usage

| Action | Default shortcut |
|---|---|
| Translate the selected text | **Ctrl+F10** |
| Thesaurus (same language) for the selected text | **Ctrl+F11** |
| Translate the word under the mouse | **Ctrl+Right-click** |
| Thesaurus for the word under the mouse | **Ctrl+Shift+Right-click** |
| Convert a number, price or measurement | The same shortcuts on e.g. `$25`, `100 ₪`, `5 km`, `72°F` |
| Manual lookup | Left-click the tray icon, type the word into the frame, press Enter |
| Converter | Tray icon → **Converter…**, or the **Convert** tab in the popup |

All four shortcuts can be changed (or disabled) in **Settings** (tray icon → Settings…, or the gear in the popup).
Settings has four tabs: **Languages & shortcuts**, **Behavior & converter**, **Translation sources** and **About**
(version, links, data sources, and system details to copy into a bug report).

* The direction is automatic: text in **My language** is translated into the **Other language**, and text in the Other
  language (or any third language) into My language. See [Languages](#languages).
* **Translate mode** shows the translation, transliteration (for non-Latin scripts), dictionary meanings (with
  back-translations), synonyms in the source language and, when English is one side, synonyms of the translation.
* **Thesaurus mode** shows synonyms in the same language, plus antonyms for English and definitions where available.
* Click any word in the popup to look it up. Use **←** (or Alt+Left) to go back and the pin to keep the popup open.
* Click the **language name** in either half of the frame to correct the source language or translate into another one.
* The footer names the service that answered (e.g. *Translation source: Google Translate*) and has links that open the text
  in Google Translate, Morfix (when Hebrew is involved), Thesaurus.com (English) or Wiktionary.

## Languages

**Settings → Languages** sets the language pair:

| Setting | Default | Meaning |
|---|---|---|
| **My language** | Your Windows display language | Everything you look up that isn't in My language is translated into it |
| **Translate into** | English (when My language is English, pick the language you want here) | Text in My language is translated into this language |
| **Milon's language** | Same as My language | The language of the menus, popup and settings |

* **Coverage:** every language Google Translate supports (~130). 21 languages have full support: English, Chinese,
  Hindi, Spanish, Arabic, French, Bengali, Portuguese, Russian, Indonesian, Urdu, German, Japanese, Marathi, Telugu,
  Turkish, Tamil, Vietnamese, Korean, Italian and Hebrew. Full support means tuned detection, a Windows font for the
  script and a UI translation.
* **Detection is local and instant:** the script (Hebrew, Cyrillic, Devanagari, kana…) decides most cases. Languages
  that share a script are told apart by their typical letters and most common words (`¿Dónde está?` is Spanish).
  When it's unclear (a single word like `casa`), Google detects the language in the same request. Only if the text
  turns out to be in the target language is it sent once more, the other way.
* **What you get per pair:** with English on one side, you get the full dictionary, synonyms on both sides and
  definitions. Pairs without English (e.g. Spanish → Japanese) get the translation and source-language synonyms. For
  those synonyms Milon makes one extra request into English, in parallel, so the popup isn't slower, but it uses
  Google's free quota a little faster. Antonyms are English only.
* **Right-to-left:** Hebrew, Arabic, Urdu, Persian and other right-to-left text is shown right to left. With a Hebrew,
  Arabic or Urdu UI the whole popup and Settings window are mirrored.
* **UI translations:** the English text is the source; the other 20 languages are machine translations
  (`i18n\<code>.json`) and are open to review. Currency names come from Windows and stay in English.
* **This README in other languages:** see the [`README`](README) folder (machine-translated from this English version).

## Converter

The **Convert** tab works like Windows Calculator's converters, with the same 13 categories:
Currency, Volume, Length, Weight and Mass, Temperature, Energy, Area, Speed, Time, Power, Data, Pressure and Angle.

* **Automatic detection:** using a shortcut on a number opens the converter instead of the translator.
  The unit or currency next to the number is recognized by its symbol, currency code or common name: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` and more.
  * **Prices** are converted to your home currency, and from the home currency to USD.
  * **Measurements** are converted to their metric/imperial counterpart (km → miles, °C → °F, kg → lb...).
  * **A bare number** uses the last category and units you picked, like Calculator does.
* **Panel:** pick the category and the from/to units, type an amount, swap units, and see the value in all other units
  (or popular currencies). Click a value to make it the target unit. Ctrl+C or the copy button copies the result.
* **Rates both ways:** the result shows `1 USD = 3.3244 ILS` and the amount shows the opposite, `1 ILS = 0.3008 USD`
  (rounded to 4 decimals).
* **Exchange rates:** like Calculator, they update automatically once a day. Click **Update rates** to refresh now.
  The last rates are cached in `%APPDATA%\Milon\rates.json`, so currency conversion also works offline.
* **Settings → Behavior & converter:** sets the home currency (default: the currency of your Windows region) and can turn off
  automatic number detection.

## Popup styles

The popup shows the looked-up word and its translation side by side in one divided frame.
In the converter the frame holds the amount and the result, and the badge in the middle swaps the units.
Long sentences are stacked: source on top, translation below. Words in the lists below the frame are colored
like the half of the frame whose language they belong to.

**Settings → Popup style** offers four looks, each in light and dark:

| Style | Look |
|---|---|
| **Bridge** (default) | Two colored tiles, teal for the source and violet for the target, joined by an arrow badge |
| **Dictionary page** | Paper tones, serif headwords, a double-line frame with a thin divider |
| **Ticket** | A ticket stub with a dashed perforation, notches, a tilted `EN → HE` stamp and a black header |
| **Classic** | The plain 1.0 look: word above translation, no tiles, tags or logo, and neutral word chips |

| Bridge | Dictionary page | Ticket | Classic |
|---|---|---|---|
| <img src="design/snapshots/Bridge-light-translate.png" width="200"> | <img src="design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="design/snapshots/Ticket-light-translate.png" width="200"> | <img src="design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="design/snapshots/Classic-dark-convert.png" width="200"> |

* **More screenshots:** every style, view and theme is in [`design/snapshots`](design/snapshots).
  Open `design\snapshots.html` locally for a switchable gallery.
* **Regenerating them:** run `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Original mockup:** `design\popup-mockup.html`.

## Dark mode

**Settings → Theme** offers **System** (default), **Light** or **Dark**.
With **System**, the app follows Windows (*Settings → Personalization → Colors → Choose your default app mode*)
and switches live when you change it.

* **Popup:** each popup style has its own light and dark palette.
* **Settings window:** uses WPF's native Windows 11 (Fluent) theme with a dark title bar.
* **Tray menu:** uses the WinForms system color mode.

## How text is captured

1. **UI Automation**: reads the selection or the word under the cursor directly (Word, Edge, Notepad, most modern apps), with no side effects.
   It also reads the text of links, buttons and labels. Browsers (Chrome, Edge, Firefox, Electron apps) build their
   accessibility data only when first asked, so if a browser has nothing yet, Milon asks again after a moment.
2. **Ctrl+C** (keyboard shortcut): copies the selection, then restores your clipboard. This is skipped in terminals, where Ctrl+C would interrupt the running program.
3. **OCR** (optional, on by default): reads the word from the screen with Windows' built-in, on-device OCR, for text
   in images, scanned PDFs and apps that don't expose their text. The screen around the cursor is captured the moment
   you press the shortcut and kept in memory only. OCR runs only when the steps above find nothing and takes about 10–50 ms.
   It reads the languages whose Windows OCR is installed (English and most European languages, Russian, Chinese,
   Japanese, Korean…); Windows has no OCR for Hebrew, Thai or Indic scripts, and text Windows can't read is ignored
   rather than guessed.
4. **Double-click** (mouse shortcut only, optional): selects the word under the cursor, then copies it. This is skipped on buttons, links (including text inside a link), list items and in Explorer.

When nothing is found, one line describing what was under the cursor (never its text) is written to `error.log`, to help diagnose apps Milon can't read.

## Data sources

* Translation, dictionary, synonyms and definitions come from the Google Translate web endpoint (free, no key).
* Extra English synonyms and antonyms come from [Datamuse](https://www.datamuse.com/api/) (free, no key).
* Synonyms in other languages are derived from words that share English meanings with the looked-up word
  (Thesaurus mode also expands through the top two English meanings).
* Exchange rates come from [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, free, no key, updated daily).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) is the fallback.
  Unit conversion factors are built in and match Windows Calculator.

### When Google Translate limits requests

Google's free web endpoint is unofficial and throttles busy IP addresses (offices often share one), so its limit can't be raised.
The [Cloud Translation quotas](https://cloud.google.com/translate/quotas) apply only to the paid, key-based Cloud Translation API,
which has no dictionary or synonym data. Milon handles the limit instead:

* **Cache:** lookups are remembered in `%APPDATA%\Milon\cache.json` (up to 1,500 entries, 30 days), so repeated words don't
  call Google again. Thesaurus mode makes at most 3 requests per word.
* **Cool-down:** after Google refuses, Milon stops asking it for 2 minutes (doubling up to 30 minutes while it keeps refusing).
* **Backup sources**, used automatically in this order:
  1. **Azure Translator**, if you add your own key in **Settings → Translation sources**.
     The free F0 tier includes 2 million characters a month. It translates every language; dictionary lookups work
     between English and about 50 languages. You can also make Azure the main source.
  2. **[Wiktionary](https://en.wiktionary.org)** through [freedictionaryapi.com](https://freedictionaryapi.com) (free, no key,
     1,000 requests an hour) for single words and short phrases when English is one side: English meanings of words in
     other languages, and English definitions, synonyms and translations. Inflected words (e.g. `casas`) are looked up
     by their base form.
     Wiktionary content is [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); the popup links to the source page.
  3. **[MyMemory](https://mymemory.translated.net)** (free, no key) for sentences, for pairs without English, and for
     words Wiktionary can't translate. It allows 5,000 characters a day, or 50,000 if you enter an e-mail address in Settings.
* The popup footer shows which source answered (e.g. *Translation sources: Wiktionary · MyMemory*). You only get an error if every source fails.

#### Getting a free Azure Translator key

1. In the [Azure portal](https://portal.azure.com), choose **Create a resource → Translator**.
2. Pick the **Free F0** pricing tier and a region (or Global).
3. Open the resource's **Keys and Endpoint** page and copy **Key 1** and the **Location/Region**.
4. Paste them into **Settings → Translation sources** and click **Test key**.

The key is stored encrypted for your Windows user (DPAPI), not as plain text.

## Build from source

Requires the .NET 10 SDK on Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
.\build-installer.ps1 -Runtime win-x64, win-arm64    # also dist\Milon-<version>-arm64.msi
.\packaging\build-msix.ps1                           # dist\Milon-<version>.msixbundle for the Microsoft Store
```

* **`build-installer.ps1`:** checks the UI string tables, publishes a self-contained single-file `Milon.exe` per
  runtime, runs the offline self-test (skipped for ARM64 on an x64 PC) and builds the MSI.
  The MSI is built with [WiX Toolset](https://wixtoolset.org) v5, which `dotnet build` downloads automatically.
  The installer sources are in `installer\`. The app icon `assets\Milon.ico` is drawn by `IconFactory.cs`; after changing
  the design, recreate it with `Milon.exe --export-icon assets\Milon.ico` (or delete it and run the script again).
* **`packaging\build-msix.ps1`:** builds the Store version (`-p:MilonStore=true`), which uses the package's startup task
  instead of the registry for *Start with Windows*, leaves updates to the Store, and keeps its data in the package's
  folder. Package identity comes from `packaging\store-identity.json`; the logos are drawn by `Milon.exe --export-logos`.
  The packaging tools come from the `Microsoft.Windows.SDK.BuildTools` NuGet package, so no Windows SDK install is needed.
  The Store signs the uploaded bundle; `-CertificateThumbprint` signs a local test package.
* **CI:** GitHub Actions builds both MSIs and the Store bundle on every push to `main` (`.github/workflows/ci.yml`).
* **Releasing:** bump `<Version>` in `Milon.csproj`, update `CHANGELOG.md`, `README.md` and the translated READMEs in
  `README\`, commit, then push a tag `vX.Y`. The [release workflow](.github/workflows/release.yml) builds the MSIs,
  signs them through SignPath (once set up), and creates a **draft** release with `SHA256SUMS.txt`. Publishing the
  draft triggers the winget update ([winget.yml](.github/workflows/winget.yml)); upload the `store-package` artifact to
  Partner Center. Newer MSIs upgrade older installs in place. See [docs/launch-playbook.md](docs/launch-playbook.md)
  for the one-time setup.
* **winget manifest:** `packaging\New-WingetManifest.ps1` writes the manifest for the MSIs in `dist\` (first submission).
* **Website:** `site\index.html`, published to GitHub Pages by [pages.yml](.github/workflows/pages.yml) together with
  `design\snapshots`.
* **Self-test:** also renders every popup style off-screen, and the popup and every Settings tab in all 21 UI languages
  (checking that nothing is cut off and that the converter's unit pickers line up). `--snapshots <folder>` saves them as PNGs.
* **UI strings:** user-visible text is written in English inside `L.T("…")` / `L.F("…", args)` (see `Localization.cs`).
  After adding or changing strings, run `./i18n/Update-Strings.ps1 -Translate`: it updates the English catalog
  (`i18n\en.json`) and machine-translates the new strings into the other 20 languages (marked `"reviewed": false`).
  Without `-Translate` it only reports what's missing; `-Check` fails the build when a table is out of date.

### Files

* **Self-test log:** `%APPDATA%\Milon\selftest.log` (add `--offline` to skip the network checks).
* **Settings and errors:** `%APPDATA%\Milon\settings.json` and `error.log` in the same folder.
* **Lookup cache:** `%APPDATA%\Milon\cache.json`. It's safe to delete.
* **Upgrading from Instant Translator:** settings from the old `%APPDATA%\InstantTranslator` folder are copied on first start.
* **Microsoft Store version:** the same files live in the package's own folder
  (`%LocalAppData%\Packages\<package>\LocalState`; tray menu → **Open data folder**), which Windows removes on uninstall.
  On first start it copies `settings.json` and `rates.json` from an earlier MSI install.

## Known limitations

* Apps running as administrator can't be read unless Milon also runs as administrator.
* Text in scripts without Windows OCR (Hebrew, Thai, Indic scripts…) can't be read inside images and image-only PDFs.
* Unit recognition covers common symbols, currency codes and unit spellings. Use the drop-downs for anything it doesn't recognize.
* Pairs without English have no dictionary entries (Google doesn't provide them) and, when Google limits requests,
  only a MyMemory translation.
* "Did you mean" without Google comes from Windows' spell checker, so it covers only the languages Windows has spell
  checking installed for, and its guesses are less reliable than Google's.
* UI translations other than English are machine-made; corrections are welcome
  (see [CONTRIBUTING](CONTRIBUTING.md#review-a-ui-translation)).

## Roadmap

* Signed installers through SignPath Foundation (see [Code signing policy](#code-signing-policy))

## Privacy

Milon has no accounts, ads, analytics or telemetry. It sends the text you look up to the translation services listed
under [Data sources](#data-sources), downloads exchange rates, and (MSI version) checks GitHub once a day for a new
release. Everything else stays on your PC. Full details: [PRIVACY.md](PRIVACY.md).

## Code signing policy

Milon's release installers are built from this repository by GitHub Actions
([release workflow](.github/workflows/release.yml)) and are being set up for free code signing provided by
[SignPath.io](https://about.signpath.io), with a certificate by [SignPath Foundation](https://signpath.org).
Until that is approved, the MSIs on the Releases page are unsigned; the Microsoft Store version is signed by Microsoft.

* **Committers and reviewers:** [@elSagie](https://github.com/elSagie)
* **Approvers:** [@elSagie](https://github.com/elSagie)
* **Privacy policy:** [PRIVACY.md](PRIVACY.md). This program will not transfer any information to other networked
  systems unless specifically requested by the user or the person installing or operating it, apart from the
  services listed there.

## Contributing

Bug reports, ideas and corrections to the UI translations are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md), and
[SECURITY.md](SECURITY.md) for reporting security problems.

## License

[MIT](LICENSE). Milon sends the text you look up to Google Translate and Datamuse (and, when needed, to Azure Translator,
freedictionaryapi.com and MyMemory), downloads exchange rates from the services listed under [Data sources](#data-sources),
and checks GitHub for new versions. Those services' own terms apply. Dictionary data from Wiktionary is licensed under
CC BY-SA 4.0. Milon is an independent project, not affiliated with Google or Microsoft.
