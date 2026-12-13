# Changelog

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

First release of **Milon**, a Hebrew ⇄ English on-click translator, thesaurus and converter for Windows.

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
