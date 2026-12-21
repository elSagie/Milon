# Changelog

## 2.2.2

Faster lookups, "Did you mean" for misspelled words, and new ways to install Milon with a notice when a new
version is out.

* **Update notices:** the MSI version checks GitHub once a day and shows a tray notice when a newer release exists;
  click it to open the download page. Each version is announced once. **Check for updates…** in the tray menu checks
  now, and **Settings → Behavior & converter** can turn the daily check off. Nothing is downloaded automatically.
* **Windows on ARM:** a native ARM64 installer (`Milon-2.2.2-arm64.msi`) next to the x64 one.
* **Microsoft Store package:** `packaging\build-msix.ps1` builds the Store version. It starts with Windows through the
  package's startup task (also shown in Task Manager → Startup apps), is updated by the Store, and keeps its data in
  the package's own folder, copying settings from an earlier MSI install on first start.
* **winget:** `packaging\New-WingetManifest.ps1` writes the Windows Package Manager manifest (`EliSagie.Milon`), and
  publishing a release submits new versions automatically.
* **Release workflow:** pushing a version tag builds both MSIs and the Store bundle, signs the MSIs through SignPath
  once that is set up, and creates a draft release with SHA256 checksums.
* **Privacy policy** ([PRIVACY.md](PRIVACY.md)), also summarized on the installer's license page.
* **Website** (`site\`, GitHub Pages), contributor guide, security policy and issue forms, including one for
  correcting UI translations.
* **"Did you mean":** when Google Translate thinks a word or short phrase is misspelled (e.g. `transportassion`),
  Milon doesn't guess a translation: the translation box stays empty and the popup says
  **No dictionary entries for this text. Did you mean: *transportation***. Click the suggestion to look it up
  (**Back** returns to the original word). Longer text is still translated, with the suggestion under it.
  When Google is limiting requests and Azure Translator or a backup source answers, Windows' built-in spell checker
  (on this PC, nothing is sent) suggests the spelling instead, for the languages Windows has spell checking installed
  for. A single typo per word (`missspelled`, `teh`) is treated as certain and the box stays empty; a less certain
  guess keeps the translation and shows "Did you mean" under it; a far-off guess isn't shown.
* **Faster lookups**, especially when Azure Translator answers (Google limiting requests, or Azure chosen in Settings):
  * The popup shows the translation as soon as it arrives (typically 0.1–0.3 s); synonyms and definitions fill in
    a moment later, with "Loading synonyms…" in the meantime.
  * Wiktionary (definitions for Azure lookups, the slowest source) is asked at the same time as Azure, not after it.
  * When the shortcut is pressed, Milon opens connections to the services it's about to use while it reads the word,
    with tiny requests that need no key and count against no quota. Connections use HTTP/2 and stay open for
    10 minutes.
  * With an Azure key, Milon no longer waits for Google when it's slow (Azure is asked too after 1.2 s) or recently
    refused requests (both are asked at once, and the first answer is shown).
  * `Milon.exe --benchmark` times lookups with your settings: the warm average for an English word went from about
    0.7 s to under 0.2 s until the translation is shown.
* **README:** a **Requirements** section in all 21 languages (Windows 10 version 1809 or later, or Windows 11, x64 or
  ARM64; no .NET to install, since the installers include the .NET 10 runtime; an Internet connection), and the unit
  and currency detection is described without tying it to particular languages.
* The privacy policy now also covers OCR screen reading and on-device spell checking.

## 2.2

* **Better word detection:** Ctrl+RightClick (and the keyboard shortcut) now finds words it used to miss:
  * **Browsers:** Chrome, Edge, Firefox and Electron apps build their accessibility data only when first asked and drop
    it after a while, so the first lookup after a pause often found nothing (for example a sender's name in Gmail).
    Milon now asks again after a moment, only in browsers and only when the first answer looks unfinished.
  * **Links, buttons and labels:** their text is read even when the word itself can't be (for example a book title
    link on a shopping site). Text deep inside a web page is found too.
  * **Safer double-click:** Milon no longer double-clicks text that is inside a link or button.
* **OCR (Settings → Behavior):** when the word can't be read any other way, Milon reads it from the screen with
  Windows' built-in, on-device OCR: text in images, scanned PDFs and apps that don't expose their text. The screen
  around the cursor is captured when the shortcut is pressed and kept in memory only; OCR runs only after the other
  methods find nothing (about 10–50 ms). Clicking part of an e-mail or web address gives just that part, and a number
  keeps its unit or currency. Windows has no OCR for Hebrew, Thai or Indic scripts; text it can't read is ignored
  rather than guessed.
* **Diagnostics:** when nothing is found, one line describing what was under the cursor (never its text) is written
  to `error.log`.
* **Better UI translations:** wrong machine translations were fixed in 19 languages, e.g. the "Update rates" button
  (it often read as "update speed" or "fees"), the Light/Dark theme names, "Test key", "Start with Windows", converter
  categories and units, and the Milon name (no longer transliterated). Examples you type, such as `Ctrl+RightClick`,
  `5 km` and `westeurope`, are shown as you have to type them.
* **README in 21 languages:** translated READMEs are in the [`README`](README) folder.
* **About tab (Settings → About):** version, copyright and license, links to the project page, the change log and
  problem reports, the data sources, and this computer's Windows version and installed OCR languages. **Copy details**
  copies them (no settings values or keys) for a bug report; **Open data folder** opens the settings, cache and log folder.
* Normal lookups are as fast as before: the extra steps run only when a word isn't found. The installer is about 6 MB
  larger (Windows OCR access).

## 2.1

* **Converter rates in both directions:** each half of the frame shows its own rate, `1 USD = 3.3244 ILS` under the
  result and `1 ILS = 0.3008 USD` under the amount, so the two unit pickers line up. Rates are rounded to 4 decimals
  (very small rates keep 4 significant digits).
* **Tabbed Settings:** the Settings window has three tabs instead of one long page: **Languages & shortcuts**
  (languages, keyboard and mouse shortcuts), **Behavior & converter** and **Translation sources**. The window keeps
  its size when you switch tabs, and if a value can't be saved, the tab with the problem opens.

## 2.0

Milon now translates between **any languages**, and its UI speaks 21 languages.

* **All languages:** translation works for the ~130 languages Google Translate supports. 21 languages get full
  support: tuned language detection, Windows fonts for their scripts, and a UI translation.
* **My language / Other language (Settings → Languages):** text in My language is translated into the Other language;
  text in the Other language, or in any third language, is translated into My language. Settings from 1.x keep
  their language pair with an English UI, so nothing changes until you pick other languages.
* **Fast detection:** the language is found locally from its script (Hebrew, Cyrillic, Devanagari, kana…) plus small
  word and letter profiles for languages that share a script (English/Spanish, Hindi/Marathi, Arabic/Urdu,
  Chinese/Japanese). When that can't tell, Google detects it in the same request, so there's no extra wait.
* **Change the language in the popup:** click the language name in either half of the frame to correct the source
  language or translate into another language.
* **Synonyms in every language:** synonyms of languages other than English are derived from shared English meanings,
  the way Hebrew synonyms always were. For pairs without English (e.g. Spanish → Hebrew), Milon makes one extra
  request into English, in parallel, so the popup isn't slower; it does use up Google's free quota a little faster.
* **UI languages (Settings → Languages → Milon's language):** menus, popup, settings and messages in English,
  Arabic, Bengali, Chinese, French, German, Hebrew, Hindi, Indonesian, Italian, Japanese, Korean, Marathi, Portuguese,
  Russian, Spanish, Tamil, Telugu, Turkish, Urdu or Vietnamese. Hebrew, Arabic and Urdu UIs are right-to-left.
  The translations other than English are machine-made (Hebrew corrected by hand) and open to review.
* **Backup sources for every language:** Azure Translator and MyMemory translate any pair (both detect the language
  when Milon can't); Wiktionary is used when English is one side.
* **Long Chinese, Japanese or Hindi text** is shortened to fit Google's request size instead of failing.
* **Unchanged:** the converter still recognizes English and Hebrew unit words (symbols like `$`, `€`, `km`, `°F` work
  in any language).

## 1.4

* **New app icon:** an orange tile with two swap arrows around "A", a clicking cursor and "文". Every size is drawn
  natively, and the tray icon uses a simplified version (arrows and cursor) at the exact size for your display scaling,
  so it stays sharp at 16 px.
* **Translation source in the footer:** every popup now ends with "Translation source: …" (e.g. Google Translate,
  Azure Translator or Wiktionary · MyMemory). This replaces the long "Google Translate is limiting requests…" note.

## 1.3

Fewer "Google Translate is temporarily limiting requests" errors:

* **Backup sources:** when Google refuses, Milon automatically uses the next source, in this order:
  * **Azure Translator** (optional: your own free key in Settings → Translation sources; it can also be the main source).
  * **Wiktionary** via freedictionaryapi.com: English meanings of Hebrew words; English definitions, synonyms and
    Hebrew translations. Inflected and prefixed Hebrew words are looked up by their base form.
  * **MyMemory:** sentences, plus English words Wiktionary can't translate. An optional e-mail in Settings raises its
    daily limit.
* **Source shown:** the popup says when backup sources were used and names them in the footer (with a link to the Wiktionary page).
* **Lookup cache:** lookups are saved in `%APPDATA%\Milon\cache.json`, so repeated words need no request.
* **Cool-down:** Google is skipped for a few minutes after it refuses, instead of being asked again.
* **Thesaurus requests:** Thesaurus mode makes at most 3 requests per Hebrew word, one at a time (was up to 5 at once).
* **Security:** the Azure key is stored encrypted for your Windows user (DPAPI).
* **Version names:** versions are now named *Major.Minor* (`1.3`, installer `Milon-1.3-x64.msi`). Hotfixes add a third number.

## 1.2.0

* **Fixed:** some Hebrew words with niqqud showed a box inside the word (e.g. אוֹרִיגִינָלִי, רִאשׁוֹנִי).
  The popup no longer uses the "Segoe UI Variable" fonts, which WPF can't shape fully. The self-test now checks every
  popup font for missing Hebrew glyphs.
* **New:** **Classic** popup style (Settings → Popup style), the plain 1.0 look: word above translation, no tiles,
  tags or logo, and neutral word chips.

## 1.1.0

### New popup design
* **Divided frame:** the word and its translation sit side by side in one frame, with language tags (EN / HE).
  The converter uses the same frame for amount | result, and the middle badge swaps the units.
  Long sentences are stacked vertically.
* **Three styles**, chosen in **Settings → Popup style**, each in light and dark:
  **Bridge** (default), **Dictionary page** and **Ticket**.
* **Color-coded word chips:** words below the frame take the color of their language's half of the frame.
* **Header:** a Milon logo mark (מ) replaces the plain title.
* **Typing:** you type straight into the frame (left half) and press Enter. The separate search box is gone.
* **Alternative translations:** up to three are listed under the translation and can be clicked.

### Other
* **Self-test:** renders every style off-screen. `--snapshots <folder>` saves them as PNG screenshots.

## 1.0.0

First release of **Milon**, an on-click translator, thesaurus and converter for Windows.

### Translate and thesaurus
* **Shortcuts:** translate the selected text with **Ctrl+F10**, or the word under the mouse with **Ctrl+Right-click**.
* **Language:** Hebrew or English is detected automatically and translated to the other one.
* **Results:** the translation, transliteration, dictionary meanings, and synonyms in both languages.
* **Thesaurus:** synonyms in the same language with **Ctrl+F11** or **Ctrl+Shift+Right-click**, plus antonyms and definitions for English.
* **Customizable:** all shortcuts can be changed in Settings.

### Convert
* **Automatic:** the same shortcuts on a number, price or measurement (`$25`, `100 ₪`, `5 km`, `72°F`) open the converter.
* **Categories:** Windows Calculator's 13 conversion categories, including currency.
* **Exchange rates:** updated automatically once a day; **Update rates** refreshes them on demand. The last rates are kept for offline use.

### General
* **Theme:** follows Windows light/dark mode, or can be set to Light or Dark.
* **Startup:** optional start with Windows.
* **Installer:** per-user MSI. No administrator rights or .NET installation needed.
