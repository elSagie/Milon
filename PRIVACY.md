# Milon privacy policy

**English** · [עברית](#מדיניות-פרטיות)

*Effective December 21, 2026 · applies to Milon 2.2 and later (MSI, winget and Microsoft Store versions)*

Milon is a free, open-source tray app. It has **no accounts, no ads, no analytics and no telemetry**. The developer
receives no data from it. Milon contacts online services only to do what you ask it to do, as listed below.

## What leaves your PC, and when

| When | What is sent | To |
|---|---|---|
| You look up text (shortcut, mouse click, tray or popup) | The text you looked up and the language pair | Google Translate (`translate.googleapis.com`) |
| English thesaurus lookups | The English word | Datamuse (`api.datamuse.com`) |
| Google Translate refuses requests (backup sources) | The text you looked up | Your own Azure Translator resource (`api.cognitive.microsofttranslator.com`), **only if you entered a key**; Wiktionary through `freedictionaryapi.com`; MyMemory (`api.mymemory.translated.net`), with your e-mail address **only if you entered one** in Settings |
| Once a day, and when you click **Update rates** | Nothing but the request itself | ExchangeRate-API (`open.er-api.com`), or the fawazahmed0 currency API (`cdn.jsdelivr.net`, `currency-api.pages.dev`) as a fallback |
| Once a day (MSI and winget versions; can be turned off in **Settings → Behavior & converter**) | Nothing but the request itself (Milon's version is in the user agent) | GitHub (`api.github.com`) to see whether a newer release exists |
| You click a link in the popup footer | The looked-up text, in the link | The site you chose: Google Translate, Morfix, Thesaurus.com or Wiktionary, in your browser |

Like any Internet request, these requests reveal your IP address to the service. Each service's own privacy
policy applies to what it receives.

## What stays on your PC

Milon keeps these files in `%APPDATA%\Milon` (Microsoft Store version: the package's own data folder; use
**Open data folder** in the tray menu):

* `settings.json`: your preferences. An Azure Translator key is stored **encrypted** for your Windows user (DPAPI).
* `cache.json`: recent lookups and their results, so repeated lookups are instant. It's safe to delete.
* `rates.json`: the last exchange rates, so the converter works offline.
* `error.log` and `selftest.log`: technical logs. They're never sent anywhere.

**Clipboard:** to read selected text, Milon may copy the selection, and by default restores your clipboard
afterwards. It doesn't keep clipboard history.

**Keyboard and mouse:** Milon registers only its own shortcuts and watches for its mouse shortcuts. It doesn't log
keys, clicks or screen contents.

**Screen reading (OCR):** when the word under the pointer can't be read any other way, Milon captures a small area of
the screen around the pointer and reads it with Windows' built-in OCR, on your PC. The capture is kept in memory only
and is never saved or sent anywhere. When no word is found, one line describing what was under the pointer (the kind
of window or control, never its text) is written to `error.log`.

**Spell checking:** when Google Translate doesn't answer, Milon checks the spelling of the looked-up word with Windows'
built-in spell checker, on your PC. Nothing is sent for this.

## Removing your data

Uninstall Milon (**Settings → Apps → Installed apps → Milon**) and delete `%APPDATA%\Milon`. The Microsoft Store
version's data folder is removed by Windows when you uninstall it.

## Children

Milon doesn't collect personal information from anyone, including children.

## Changes and contact

Changes to this policy are listed in the [CHANGELOG](CHANGELOG.md) and the policy's history on GitHub.
Questions: open an issue at <https://github.com/elSagie/Milon/issues>.

---

<div dir="rtl">

## מדיניות פרטיות

*בתוקף מ-21 בדצמבר 2026 · חלה על מילון 2.2 ואילך (גרסת MSI, ‏winget וחנות Microsoft)*

מילון הוא יישום חינמי בקוד פתוח. **אין בו חשבונות, פרסומות, אנליטיקה או טלמטריה**, והמפתח לא מקבל ממנו שום מידע.
מילון פונה לשירותים מקוונים רק כדי לבצע את מה שביקשת:

* **כשאתה מחפש טקסט:** הטקסט וצמד השפות נשלחים ל-Google Translate; מילים באנגלית לתזאורוס נשלחות ל-Datamuse.
  כש-Google מגביל בקשות, הטקסט נשלח למקורות הגיבוי: משאב Azure Translator שלך (**רק אם הזנת מפתח**),
  ‏Wiktionary דרך freedictionaryapi.com ו-MyMemory (עם כתובת הדוא"ל שלך **רק אם הזנת אותה**).
* **שערי מטבע:** פעם ביום, ובלחיצה על "עדכן שערים", מילון מוריד שערים מ-ExchangeRate-API או מ-currency-api. לא נשלח מידע עליך.
* **בדיקת עדכונים:** פעם ביום (בגרסת MSI ו-winget; אפשר לכבות בהגדרות ← התנהגות וממיר) מילון בודק ב-GitHub אם יצאה גרסה חדשה.
* **קישורים בתחתית החלון** פותחים בדפדפן את האתר שבחרת עם הטקסט שחיפשת.

כמו בכל בקשה באינטרנט, השירותים רואים את כתובת ה-IP שלך, ומדיניות הפרטיות של כל שירות חלה על מה שהוא מקבל.

**מה נשמר אצלך בלבד:** ההגדרות (מפתח Azure נשמר מוצפן), מטמון החיפושים האחרונים, שערי המטבע ויומני שגיאות,
בתיקייה ‎`%APPDATA%\Milon`‎ (בגרסת החנות: תיקיית הנתונים של החבילה). מילון לא שומר הקשות, לחיצות, תוכן מסך או היסטוריית לוח.
**זיהוי תווים מהמסך (OCR):** כשאי אפשר לקרוא את המילה שמתחת לסמן בדרך אחרת, מילון מצלם אזור קטן במסך סביב הסמן ומזהה
את הטקסט בעזרת ה־OCR המובנה של Windows, במחשב שלך. הצילום נשמר בזיכרון בלבד ולעולם לא נשמר בקובץ ולא נשלח.
**בדיקת איות:** כש־Google Translate לא עונה, מילון בודק את איות המילה בעזרת בודק האיות המובנה של Windows, במחשב שלך, בלי לשלוח דבר.
כדי להסיר את הנתונים: הסר את מילון ומחק את התיקייה.

שאלות: <https://github.com/elSagie/Milon/issues>

</div>
