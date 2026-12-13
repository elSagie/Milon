# Milon

**English** · [עברית](<מילון - קרא-אותי.md>)

**Milon** (מילון, "dictionary") is a small Windows tray utility, in the spirit of Babylon. It translates **Hebrew ⇄ English** on click,
shows a **thesaurus** for both languages and **converts** prices and measurements like Windows Calculator.

Current version: **1.4** (see [CHANGELOG](CHANGELOG.md)).

<img src="design/snapshots/Bridge-light-translate.png" alt="Milon popup: 'happy' translated to Hebrew, Bridge style" width="440">

## Install

Download the latest **Milon-x.y-x64.msi** from the [Releases](../../releases) page and run it.

* **No admin or .NET needed:** it installs for the current user into `%LocalAppData%\Programs\Milon`, with a Start menu shortcut.
* **SmartScreen:** the installer isn't code-signed yet. If Windows SmartScreen warns, choose **More info → Run anyway**.
* **Uninstall:** use **Settings → Apps → Installed apps → Milon**. This also removes the *Start with Windows* entry.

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

* The language is detected automatically; Hebrew is translated to English and English to Hebrew.
* **Translate mode** shows the translation, transliteration, dictionary meanings (with back-translations),
  synonyms in the source language and synonyms of the translation in the target language.
* **Thesaurus mode** shows synonyms in the same language, plus antonyms and definitions for English.
* Click any word in the popup to look it up. Use **←** (or Alt+Left) to go back and the pin to keep the popup open.
* The footer names the service that answered (e.g. *Translation source: Google Translate*) and has links that open the text
  in Morfix, Google Translate or Thesaurus.com.

## Converter

The **Convert** tab works like Windows Calculator's converters, with the same 13 categories:
Currency, Volume, Length, Weight and Mass, Temperature, Energy, Area, Speed, Time, Power, Data, Pressure and Angle.

* **Automatic detection:** using a shortcut on a number opens the converter instead of the translator.
  The unit or currency next to the number is recognized, in English or Hebrew: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` and more.
  * **Prices** are converted to your home currency, and from the home currency to USD.
  * **Measurements** are converted to their metric/imperial counterpart (km → miles, °C → °F, kg → lb...).
  * **A bare number** uses the last category and units you picked, like Calculator does.
* **Panel:** pick the category and the from/to units, type an amount, swap units, and see the value in all other units
  (or popular currencies). Click a value to make it the target unit. Ctrl+C or the copy button copies the result.
* **Exchange rates:** like Calculator, they update automatically once a day. Click **Update rates** to refresh now.
  The last rates are cached in `%APPDATA%\Milon\rates.json`, so currency conversion also works offline.
* **Settings → Converter:** sets the home currency (default: the currency of your Windows region) and can turn off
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
2. **Ctrl+C**: copies the selection, then restores your clipboard. This is skipped in terminals, where Ctrl+C would interrupt the running program.
3. **Double-click** (mouse shortcut only, optional): selects the word under the cursor, then copies it. This is skipped on buttons, links, list items and in Explorer.

## Data sources

* Translation, dictionary, English synonyms and definitions come from the Google Translate web endpoint (free, no key).
* Extra English synonyms and antonyms come from [Datamuse](https://www.datamuse.com/api/) (free, no key).
* Hebrew synonyms are derived from Hebrew words that share English meanings with the looked-up word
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
     The free F0 tier includes 2 million characters a month, with Hebrew ⇄ English dictionary lookups.
     You can also make Azure the main source.
  2. **[Wiktionary](https://en.wiktionary.org)** through [freedictionaryapi.com](https://freedictionaryapi.com) (free, no key,
     1,000 requests an hour) for single words and short phrases: English meanings of Hebrew words, and English definitions,
     synonyms and Hebrew translations. Inflected and prefixed Hebrew words (הלכתי, בבית) are looked up by their base form.
     Wiktionary content is [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); the popup links to the source page.
  3. **[MyMemory](https://mymemory.translated.net)** (free, no key) for sentences, and for English words Wiktionary
     can't translate. It allows 5,000 characters a day, or 50,000 if you enter an e-mail address in Settings.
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
.\bin\Release\net10.0-windows\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows\Milon.exe --selftest   # parser, conversion and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** publishes a self-contained single-file `Milon.exe`, runs the offline self-test and builds the MSI.
  The MSI is built with [WiX Toolset](https://wixtoolset.org) v5, which `dotnet build` downloads automatically.
  The installer sources are in `installer\`. The app icon `assets\Milon.ico` is drawn by `IconFactory.cs`; after changing
  the design, recreate it with `Milon.exe --export-icon assets\Milon.ico` (or delete it and run the script again).
* **CI:** GitHub Actions builds the MSI on every push to `main` (see `.github/workflows/ci.yml`).
* **Releasing:** bump `<Version>` in `Milon.csproj`, update `CHANGELOG.md` and both READMEs, build, then run
  `gh release create vX.Y dist\Milon-X.Y-x64.msi`. Newer MSIs upgrade older installs in place.
* **Self-test:** also renders every popup style off-screen. `--snapshots <folder>` saves them as PNGs.

### Files

* **Self-test log:** `%APPDATA%\Milon\selftest.log` (add `--offline` to skip the network checks).
* **Settings and errors:** `%APPDATA%\Milon\settings.json` and `error.log` in the same folder.
* **Lookup cache:** `%APPDATA%\Milon\cache.json`. It's safe to delete.
* **Upgrading from Instant Translator:** settings from the old `%APPDATA%\InstantTranslator` folder are copied on first start.

## Known limitations

* Apps running as administrator can't be read unless Milon also runs as administrator.
* Text inside images and PDFs rendered as images isn't detected yet (OCR is planned).
* Unit recognition covers common English and Hebrew spellings. Use the drop-downs for anything it doesn't recognize.

## Roadmap

* OCR word detection (Windows.Media.Ocr)
* Code-signed installer

## License

[MIT](LICENSE). Milon sends the text you look up to Google Translate and Datamuse (and, when needed, to Azure Translator,
freedictionaryapi.com and MyMemory), and downloads exchange rates from the services listed under [Data sources](#data-sources).
Those services' own terms apply. Dictionary data from Wiktionary is licensed under CC BY-SA 4.0.
