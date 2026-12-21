# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (hebräisch für „Wörterbuch“) ist ein kleines Windows-Hilfsprogramm für den Infobereich der Taskleiste. Es
übersetzt per Klick zwischen **zwei beliebigen Sprachen**, zeigt einen **Thesaurus** an und **rechnet** Preise und
Maßangaben um – wie der Windows-Rechner. Die Benutzeroberfläche ist in 21 Sprachen verfügbar.

Aktuelle Version: **2.2.2** (siehe [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Milon-Popup: „happy“ ins Hebräische übersetzt, Stil Brücke" width="440">

## Installation

Laden Sie die neueste **Milon-x.y-x64.msi** von der Seite [Releases](https://github.com/elSagie/Milon/releases) herunter und führen Sie sie aus.

* **Weder Administratorrechte noch .NET erforderlich:** Milon wird für den aktuellen Benutzer in `%LocalAppData%\Programs\Milon` installiert, mit einer Verknüpfung im Startmenü.
* **SmartScreen:** Das Installationsprogramm ist noch nicht codesigniert. Falls Windows SmartScreen eine Warnung anzeigt, wählen Sie **Weitere Informationen → Trotzdem ausführen**.
* **Deinstallation:** über **Einstellungen → Apps → Installierte Apps → Milon**. Dabei wird auch der Eintrag *Mit Windows starten* entfernt.

### Voraussetzungen

* **Windows:** Windows 10 Version 1809 oder neuer oder Windows 11, auf einem x64- oder ARM64-PC.
* **.NET:** nichts zu installieren. Die Installationsprogramme und die Store-Version enthalten die .NET 10-Laufzeit. Nur zum Erstellen aus dem Quellcode wird das .NET 10 SDK benötigt.
* **Internetverbindung:** für Übersetzungen, Synonyme und Wechselkurse. Der Umrechner funktioniert auch offline, mit den zuletzt heruntergeladenen Kursen.
* **Optional:** Das Lesen von Text vom Bildschirm (OCR) und Rechtschreibvorschläge nutzen die in Windows integrierte Unterstützung für die Sprachen, die in den Spracheinstellungen von Windows hinzugefügt sind.

## Verwendung

| Aktion | Standard-Tastenkürzel |
|---|---|
| Markierten Text übersetzen | **Ctrl+F10** |
| Thesaurus (gleiche Sprache) für den markierten Text | **Ctrl+F11** |
| Wort unter dem Mauszeiger übersetzen | **Ctrl+Rechtsklick** |
| Thesaurus für das Wort unter dem Mauszeiger | **Ctrl+Shift+Rechtsklick** |
| Zahl, Preis oder Maßangabe umrechnen | Dieselben Tastenkürzel, z. B. auf `$25`, `100 ₪`, `5 km`, `72°F` |
| Manuell nachschlagen | Mit der linken Maustaste auf das Infobereichssymbol klicken, das Wort in den Rahmen eingeben, Enter drücken |
| Konverter | Infobereichssymbol → **Konverter…** oder die Registerkarte **Konvertieren** im Popup |

Alle vier Tastenkürzel lassen sich in den **Einstellungen** ändern (oder deaktivieren) (Infobereichssymbol → Einstellungen…
oder das Zahnrad im Popup). Die Einstellungen haben vier Registerkarten: **Sprachen & Tastenkürzel**, **Verhalten & Konverter**,
**Übersetzungsquellen** und **Über** (Version, Links, Datenquellen und Systemdetails zum Kopieren in einen Fehlerbericht).

* Die Richtung ergibt sich automatisch: Text in **Meine Sprache** wird in die **Andere Sprache** übersetzt, Text in der
  anderen Sprache (oder einer beliebigen dritten Sprache) in Meine Sprache. Siehe [Sprachen](#languages).
* Der **Übersetzungsmodus** zeigt die Übersetzung, die Transliteration (bei nicht lateinischen Schriften),
  Wörterbuchbedeutungen (mit Rückübersetzungen), Synonyme in der Ausgangssprache und – wenn eine Seite Englisch ist –
  Synonyme der Übersetzung.
* Der **Thesaurus-Modus** zeigt Synonyme in derselben Sprache, für Englisch zusätzlich Antonyme sowie, sofern verfügbar,
  Definitionen.
* Klicken Sie auf ein beliebiges Wort im Popup, um es nachzuschlagen. Mit **←** (oder Alt+Left) gelangen Sie zurück, mit
  der Stecknadel bleibt das Popup geöffnet.
* Klicken Sie in einer der beiden Rahmenhälften auf den **Sprachnamen**, um die Ausgangssprache zu korrigieren oder in
  eine andere Sprache zu übersetzen.
* Die Fußzeile nennt den Dienst, der geantwortet hat (z. B. *Übersetzungsquelle: Google Translate*), und enthält Links, die
  den Text in Google Translate, Morfix (wenn Hebräisch beteiligt ist), Thesaurus.com (Englisch) oder Wiktionary öffnen.

<a name="languages"></a>

## Sprachen

Unter **Einstellungen → Sprachen** legen Sie das Sprachpaar fest:

| Einstellung | Standard | Bedeutung |
|---|---|---|
| **Meine Sprache** | Ihre Windows-Anzeigesprache | Alles, was Sie nachschlagen und nicht in Meine Sprache vorliegt, wird in diese Sprache übersetzt |
| **Übersetzen in** | Englisch (wenn Meine Sprache Englisch ist, wählen Sie hier die gewünschte Sprache) | Text in Meine Sprache wird in diese Sprache übersetzt |
| **Milons Sprache** | Wie Meine Sprache | Die Sprache der Menüs, des Popups und der Einstellungen |

* **Abdeckung:** alle Sprachen, die Google Translate unterstützt (rund 130). 21 Sprachen werden vollständig unterstützt:
  Englisch, Chinesisch, Hindi, Spanisch, Arabisch, Französisch, Bengalisch, Portugiesisch, Russisch, Indonesisch, Urdu,
  Deutsch, Japanisch, Marathi, Telugu, Türkisch, Tamil, Vietnamesisch, Koreanisch, Italienisch und Hebräisch.
  Vollständige Unterstützung bedeutet: abgestimmte Spracherkennung, eine Windows-Schriftart für die Schrift und eine
  übersetzte Benutzeroberfläche.
* **Die Erkennung erfolgt lokal und sofort:** In den meisten Fällen entscheidet die Schrift (Hebräisch, Kyrillisch,
  Devanagari, Kana …). Sprachen mit gemeinsamer Schrift werden anhand ihrer typischen Buchstaben und häufigsten Wörter
  unterschieden (`¿Dónde está?` ist Spanisch). Ist das Ergebnis unklar (ein einzelnes Wort wie `casa`), erkennt Google
  die Sprache in derselben Anfrage. Nur wenn sich herausstellt, dass der Text bereits in der Zielsprache vorliegt, wird er
  ein weiteres Mal in die umgekehrte Richtung gesendet.
* **Was Sie je Sprachpaar erhalten:** Ist eine Seite Englisch, erhalten Sie das vollständige Wörterbuch, Synonyme auf
  beiden Seiten und Definitionen. Paare ohne Englisch (z. B. Spanisch → Japanisch) erhalten die Übersetzung und Synonyme
  in der Ausgangssprache. Für diese Synonyme stellt Milon parallel eine zusätzliche Anfrage ins Englische – das Popup wird
  dadurch nicht langsamer, verbraucht aber das kostenlose Kontingent von Google etwas schneller. Antonyme gibt es nur
  für Englisch.
* **Rechts-nach-links:** Hebräischer, arabischer, persischer Text, Urdu und andere rechtsläufige Texte werden von rechts
  nach links dargestellt. Bei hebräischer, arabischer oder Urdu-Benutzeroberfläche werden das gesamte Popup und das
  Einstellungsfenster gespiegelt.
* **Übersetzungen der Benutzeroberfläche:** Der englische Text ist die Quelle; die übrigen 20 Sprachen sind
  maschinelle Übersetzungen (`i18n\<code>.json`) und offen für Überarbeitungen. Währungsnamen stammen von Windows und
  bleiben englisch.
* Diese Seite ist aus dem [englischen README](../README.md) übersetzt, das die maßgebliche Fassung ist.

## Konverter

Die Registerkarte **Konvertieren** funktioniert wie die Umrechner des Windows-Rechners, mit denselben 13 Kategorien:
Währung, Volumen, Länge, Gewicht und Masse, Temperatur, Energie, Fläche, Geschwindigkeit, Zeit, Leistung, Daten, Druck und Winkel.

* **Automatische Erkennung:** Wird ein Tastenkürzel auf eine Zahl angewendet, öffnet sich statt des Übersetzers der Konverter.
  Die Einheit oder Währung neben der Zahl wird an ihrem Symbol, Währungscode oder gängigen Namen erkannt: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` und mehr.
  * **Preise** werden in Ihre Heimatwährung umgerechnet, Beträge in der Heimatwährung in USD.
  * **Maßangaben** werden in ihr metrisches bzw. imperiales Gegenstück umgerechnet (km → Meilen, °C → °F, kg → lb …).
  * **Eine reine Zahl** verwendet die zuletzt gewählte Kategorie und die zuletzt gewählten Einheiten – wie im Rechner.
* **Bedienfeld:** Wählen Sie die Kategorie sowie Ausgangs- und Zieleinheit, geben Sie einen Betrag ein, tauschen Sie die
  Einheiten und sehen Sie den Wert in allen anderen Einheiten (bzw. gängigen Währungen). Ein Klick auf einen Wert macht
  ihn zur Zieleinheit. Ctrl+C oder die Kopierschaltfläche kopiert das Ergebnis.
* **Kurse in beide Richtungen:** Das Ergebnis zeigt `1 USD = 3.3244 ILS`, der Betrag die Gegenrichtung, `1 ILS = 0.3008 USD`
  (auf 4 Nachkommastellen gerundet).
* **Wechselkurse:** Wie im Rechner werden sie einmal täglich automatisch aktualisiert. Klicken Sie auf
  **Kurse aktualisieren**, um sie sofort zu aktualisieren. Die letzten Kurse werden in `%APPDATA%\Milon\rates.json`
  zwischengespeichert, sodass die Währungsumrechnung auch offline funktioniert.
* **Einstellungen → Verhalten & Konverter:** legt die Heimatwährung fest (Standard: die Währung Ihrer Windows-Region) und
  ermöglicht es, die automatische Zahlenerkennung abzuschalten.

## Popup-Stile

Das Popup zeigt das nachgeschlagene Wort und seine Übersetzung nebeneinander in einem geteilten Rahmen.
Im Konverter enthält der Rahmen den Betrag und das Ergebnis, und das Abzeichen in der Mitte tauscht die Einheiten.
Lange Sätze werden untereinander angeordnet: oben der Ausgangstext, darunter die Übersetzung. Wörter in den Listen
unterhalb des Rahmens sind in der Farbe der Rahmenhälfte eingefärbt, zu deren Sprache sie gehören.

**Einstellungen → Popup-Stil** bietet vier Varianten, jeweils hell und dunkel:

| Stil | Aussehen |
|---|---|
| **Brücke** (Standard) | Zwei farbige Kacheln, Petrol für die Ausgangs- und Violett für die Zielsprache, verbunden durch ein Pfeil-Abzeichen |
| **Wörterbuchseite** | Papiertöne, Stichwörter in Serifenschrift, ein Doppellinienrahmen mit dünner Trennlinie |
| **Ticket** | Ein Ticketabschnitt mit gestrichelter Perforation, Einkerbungen, einem schräg gesetzten `EN → HE`-Stempel und einer schwarzen Kopfzeile |
| **Klassisch** | Das schlichte Aussehen von 1.0: Wort über der Übersetzung, ohne Kacheln, Etiketten oder Logo, mit neutralen Wort-Chips |

| Brücke | Wörterbuchseite | Ticket | Klassisch |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Weitere Screenshots:** Alle Stile, Ansichten und Designs finden Sie in [`design/snapshots`](../design/snapshots).
  Öffnen Sie `design\snapshots.html` lokal für eine umschaltbare Galerie.
* **Neu erzeugen:** Führen Sie `Milon.exe --selftest --offline --snapshots design\snapshots` aus.
* **Ursprünglicher Entwurf:** `design\popup-mockup.html`.

## Dunkler Modus

**Einstellungen → Design** bietet **System** (Standard), **Hell** oder **Dunkel**.
Mit **System** folgt die App der Windows-Einstellung (*Einstellungen → Personalisierung → Farben → Standard-App-Modus auswählen*)
und wechselt sofort, wenn Sie diese ändern.

* **Popup:** Jeder Popup-Stil hat eine eigene helle und dunkle Farbpalette.
* **Einstellungsfenster:** verwendet das native Windows-11-Design (Fluent) von WPF mit dunkler Titelleiste.
* **Infobereichsmenü:** verwendet den Systemfarbmodus von WinForms.

## Wie Text erfasst wird

1. **UI Automation**: liest die Markierung oder das Wort unter dem Mauszeiger direkt aus (Word, Edge, Editor, die meisten modernen Apps), ohne Nebenwirkungen.
   Auch der Text von Links, Schaltflächen und Beschriftungen wird gelesen. Browser (Chrome, Edge, Firefox, Electron-Apps)
   erstellen ihre Barrierefreiheitsdaten erst bei der ersten Abfrage; liefert ein Browser noch nichts, fragt Milon nach
   einem kurzen Moment erneut.
2. **Ctrl+C** (Tastenkürzel): kopiert die Markierung und stellt anschließend Ihre Zwischenablage wieder her. In Terminals wird dieser Schritt übersprungen, da Ctrl+C dort das laufende Programm abbrechen würde.
3. **OCR** (optional, standardmäßig aktiviert): liest das Wort mit der integrierten, lokal arbeitenden OCR von Windows vom
   Bildschirm – für Text in Bildern, gescannten PDFs und Apps, die ihren Text nicht bereitstellen. Der Bildschirmbereich um
   den Mauszeiger wird in dem Moment aufgenommen, in dem Sie das Tastenkürzel drücken, und nur im Arbeitsspeicher
   gehalten. OCR läuft nur, wenn die vorigen Schritte nichts finden, und dauert etwa 10–50 ms.
   Erkannt werden die Sprachen, für die Windows-OCR installiert ist (Englisch und die meisten europäischen Sprachen,
   Russisch, Chinesisch, Japanisch, Koreanisch …); Windows bietet keine OCR für Hebräisch, Thai oder indische Schriften,
   und Text, den Windows nicht lesen kann, wird ignoriert statt geraten.
4. **Doppelklick** (nur beim Maus-Tastenkürzel, optional): markiert das Wort unter dem Mauszeiger und kopiert es dann. Auf Schaltflächen, Links (einschließlich Text innerhalb eines Links), Listeneinträgen und im Explorer wird dieser Schritt übersprungen.

Wird nichts gefunden, schreibt Milon eine Zeile mit einer Beschreibung dessen, was sich unter dem Mauszeiger befand (niemals dessen Text), in `error.log`, um die Diagnose von Apps zu erleichtern, die Milon nicht lesen kann.

<a name="data-sources"></a>

## Datenquellen

* Übersetzungen, Wörterbuch, Synonyme und Definitionen stammen vom Web-Endpunkt von Google Translate (kostenlos, ohne Schlüssel).
* Zusätzliche englische Synonyme und Antonyme stammen von [Datamuse](https://www.datamuse.com/api/) (kostenlos, ohne Schlüssel).
* Synonyme in anderen Sprachen werden aus Wörtern abgeleitet, die englische Bedeutungen mit dem nachgeschlagenen Wort
  teilen (der Thesaurus-Modus erweitert die Suche zusätzlich über die beiden wichtigsten englischen Bedeutungen).
* Wechselkurse stammen von [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, kostenlos, ohne Schlüssel, täglich aktualisiert).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) dient als Ausweichquelle.
  Die Umrechnungsfaktoren für Einheiten sind integriert und stimmen mit dem Windows-Rechner überein.

### Wenn Google Translate Anfragen begrenzt

Der kostenlose Web-Endpunkt von Google ist inoffiziell und drosselt stark ausgelastete IP-Adressen (in Büros teilen sich oft viele eine), daher lässt sich sein Limit nicht erhöhen.
Die [Cloud Translation-Kontingente](https://cloud.google.com/translate/quotas) gelten nur für die kostenpflichtige, schlüsselbasierte Cloud Translation API,
die keine Wörterbuch- oder Synonymdaten bietet. Milon geht stattdessen selbst mit dem Limit um:

* **Cache:** Nachschlagevorgänge werden in `%APPDATA%\Milon\cache.json` gespeichert (bis zu 1.500 Einträge, 30 Tage), sodass
  wiederholte Wörter Google nicht erneut abfragen. Der Thesaurus-Modus stellt höchstens 3 Anfragen pro Wort.
* **Abkühlphase:** Nachdem Google eine Anfrage abgelehnt hat, fragt Milon 2 Minuten lang nicht mehr bei Google an (bei
  anhaltender Ablehnung verdoppelt sich die Pause bis auf 30 Minuten).
* **Ersatzquellen**, die automatisch in dieser Reihenfolge verwendet werden:
  1. **Azure Translator**, wenn Sie unter **Einstellungen → Übersetzungsquellen** einen eigenen Schlüssel hinterlegen.
     Der kostenlose Tarif F0 umfasst 2 Millionen Zeichen pro Monat. Er übersetzt alle Sprachen; Wörterbuchabfragen
     funktionieren zwischen Englisch und etwa 50 Sprachen. Sie können Azure auch zur Hauptquelle machen.
  2. **[Wiktionary](https://en.wiktionary.org)** über [freedictionaryapi.com](https://freedictionaryapi.com) (kostenlos, ohne Schlüssel,
     1.000 Anfragen pro Stunde) für einzelne Wörter und kurze Wendungen, wenn eine Seite Englisch ist: englische
     Bedeutungen von Wörtern anderer Sprachen sowie englische Definitionen, Synonyme und Übersetzungen. Flektierte Wörter
     (z. B. `casas`) werden über ihre Grundform nachgeschlagen.
     Die Inhalte von Wiktionary stehen unter [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); das Popup verlinkt auf die Quellseite.
  3. **[MyMemory](https://mymemory.translated.net)** (kostenlos, ohne Schlüssel) für Sätze, für Sprachpaare ohne Englisch
     und für Wörter, die Wiktionary nicht übersetzen kann. Erlaubt sind 5.000 Zeichen pro Tag oder 50.000, wenn Sie in den
     Einstellungen eine E-Mail-Adresse angeben.
* Die Fußzeile des Popups zeigt, welche Quelle geantwortet hat (z. B. *Übersetzungsquellen: Wiktionary · MyMemory*). Eine Fehlermeldung erhalten Sie nur, wenn alle Quellen versagen.

#### Einen kostenlosen Azure Translator-Schlüssel erhalten

1. Wählen Sie im [Azure-Portal](https://portal.azure.com) **Create a resource → Translator**.
2. Wählen Sie den Tarif **Free F0** und eine Region (oder Global).
3. Öffnen Sie die Seite **Keys and Endpoint** der Ressource und kopieren Sie **Key 1** sowie **Location/Region**.
4. Fügen Sie beides unter **Einstellungen → Übersetzungsquellen** ein und klicken Sie auf **Schlüssel testen**.

Der Schlüssel wird für Ihr Windows-Benutzerkonto verschlüsselt gespeichert (DPAPI), nicht als Klartext.

## Aus dem Quellcode erstellen

Erfordert das .NET 10 SDK unter Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** prüft die Tabellen der UI-Texte, veröffentlicht eine eigenständige `Milon.exe` als einzelne
  Datei, führt den Offline-Selbsttest aus und erstellt das MSI.
  Das MSI wird mit dem [WiX Toolset](https://wixtoolset.org) v5 erstellt, das `dotnet build` automatisch herunterlädt.
  Die Quellen des Installationsprogramms liegen in `installer\`. Das App-Symbol `assets\Milon.ico` wird von
  `IconFactory.cs` gezeichnet; nach einer Änderung des Designs erzeugen Sie es mit `Milon.exe --export-icon assets\Milon.ico`
  neu (oder löschen es und führen das Skript erneut aus).
* **CI:** GitHub Actions erstellt das MSI bei jedem Push auf `main` (siehe `.github/workflows/ci.yml`).
* **Veröffentlichen:** Erhöhen Sie `<Version>` in `Milon.csproj`, aktualisieren Sie `CHANGELOG.md`, `README.md` und die
  übersetzten READMEs in `README\`, erstellen Sie das Projekt und führen Sie dann `gh release create vX.Y dist\Milon-X.Y-x64.msi`
  aus. Neuere MSIs aktualisieren ältere Installationen direkt.
* **Selbsttest:** rendert außerdem jeden Popup-Stil außerhalb des Bildschirms sowie das Popup und jede Registerkarte der
  Einstellungen in allen 21 Sprachen der Benutzeroberfläche (und prüft, dass nichts abgeschnitten ist und die
  Einheitenauswahl des Konverters bündig ausgerichtet ist). `--snapshots <folder>` speichert sie als PNG-Dateien.
* **UI-Texte:** Sichtbarer Text wird auf Englisch in `L.T("…")` / `L.F("…", args)` geschrieben (siehe `Localization.cs`).
  Führen Sie nach dem Hinzufügen oder Ändern von Texten `./i18n/Update-Strings.ps1 -Translate` aus: Das Skript
  aktualisiert den englischen Katalog (`i18n\en.json`) und übersetzt die neuen Texte maschinell in die übrigen
  20 Sprachen (markiert mit `"reviewed": false`). Ohne `-Translate` meldet es nur, was fehlt; `-Check` lässt den Build
  fehlschlagen, wenn eine Tabelle veraltet ist.

### Dateien

* **Selbsttest-Protokoll:** `%APPDATA%\Milon\selftest.log` (mit `--offline` werden die Netzwerkprüfungen übersprungen).
* **Einstellungen und Fehler:** `%APPDATA%\Milon\settings.json` und `error.log` im selben Ordner.
* **Nachschlage-Cache:** `%APPDATA%\Milon\cache.json`. Diese Datei kann gefahrlos gelöscht werden.
* **Upgrade von Instant Translator:** Einstellungen aus dem alten Ordner `%APPDATA%\InstantTranslator` werden beim ersten Start übernommen.

## Bekannte Einschränkungen

* Apps, die als Administrator ausgeführt werden, können nur gelesen werden, wenn Milon ebenfalls als Administrator läuft.
* Text in Schriften ohne Windows-OCR (Hebräisch, Thai, indische Schriften …) kann in Bildern und reinen Bild-PDFs nicht gelesen werden.
* Die Einheitenerkennung deckt gängige Symbole, Währungscodes und Schreibweisen von Einheiten ab. Für alles, was nicht erkannt wird, verwenden Sie die Auswahllisten.
* Sprachpaare ohne Englisch haben keine Wörterbucheinträge (Google stellt keine bereit) und, wenn Google Anfragen begrenzt,
  nur eine Übersetzung von MyMemory.
* Die Übersetzungen der Benutzeroberfläche (außer Englisch) sind maschinell erstellt; Korrekturen sind willkommen.

## Roadmap

* Codesigniertes Installationsprogramm

## Lizenz

[MIT](../LICENSE). Milon sendet den nachgeschlagenen Text an Google Translate und Datamuse (und bei Bedarf an Azure Translator,
freedictionaryapi.com und MyMemory) und lädt Wechselkurse von den unter [Datenquellen](#data-sources) aufgeführten Diensten herunter.
Es gelten die Nutzungsbedingungen dieser Dienste. Die Wörterbuchdaten von Wiktionary stehen unter der Lizenz CC BY-SA 4.0.
