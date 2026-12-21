# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · **Italiano** · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (in ebraico significa "dizionario") è una piccola utility per l'area di notifica di Windows. Traduce con un
clic tra **due lingue qualsiasi**, mostra un **dizionario dei sinonimi** e **converte** prezzi e misure come la
Calcolatrice di Windows. La sua interfaccia è disponibile in 21 lingue.

Versione attuale: **2.2.2** (vedi il [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Popup di Milon: 'happy' tradotto in ebraico, stile Ponte" width="440">

## Installazione

Scarica l'ultimo **Milon-x.y-x64.msi** dalla pagina [Releases](https://github.com/elSagie/Milon/releases) ed eseguilo.

* **Non servono privilegi di amministratore né .NET:** si installa per l'utente corrente in `%LocalAppData%\Programs\Milon`, con un collegamento nel menu Start.
* **SmartScreen:** il programma di installazione non è ancora firmato digitalmente. Se Windows SmartScreen mostra un avviso, scegli **Ulteriori informazioni → Esegui comunque**.
* **Disinstallazione:** usa **Impostazioni → App → App installate → Milon**. In questo modo viene rimossa anche la voce *Avvia con Windows*.

### Requisiti

* **Windows:** Windows 10 versione 1809 o successiva, oppure Windows 11, su un PC x64 o ARM64.
* **.NET:** niente da installare. I programmi di installazione e la versione del Microsoft Store includono il runtime .NET 10. Solo per compilare dal codice sorgente serve il .NET 10 SDK.
* **Connessione a Internet:** per le traduzioni, i sinonimi e i tassi di cambio. Il convertitore funziona anche offline, con gli ultimi tassi scaricati.
* **Facoltativo:** la lettura del testo dallo schermo (OCR) e i suggerimenti ortografici usano il supporto integrato di Windows per le lingue aggiunte nelle impostazioni della lingua di Windows.

## Utilizzo

| Azione | Scorciatoia predefinita |
|---|---|
| Tradurre il testo selezionato | **Ctrl+F10** |
| Sinonimi (nella stessa lingua) del testo selezionato | **Ctrl+F11** |
| Tradurre la parola sotto il mouse | **Ctrl+clic destro** |
| Sinonimi della parola sotto il mouse | **Ctrl+Shift+clic destro** |
| Convertire un numero, un prezzo o una misura | Le stesse scorciatoie, ad es. su `$25`, `100 ₪`, `5 km`, `72°F` |
| Ricerca manuale | Fai clic con il tasto sinistro sull'icona nell'area di notifica, digita la parola nel riquadro e premi Invio |
| Convertitore | Icona nell'area di notifica → **Convertitore…**, oppure la scheda **Convertire** nel popup |

Tutte e quattro le scorciatoie si possono modificare (o disattivare) in **Impostazioni** (icona nell'area di notifica →
Impostazioni..., oppure l'ingranaggio nel popup). Le impostazioni hanno quattro schede: **Lingue e scorciatoie**,
**Comportamento e convertitore**, **Fonti di traduzione** e **Informazioni** (versione, link, origini dei dati e
dettagli di sistema da copiare in una segnalazione di bug).

* La direzione è automatica: il testo in **La mia lingua** viene tradotto nell'**Altra lingua**, e il testo nell'Altra
  lingua (o in qualsiasi terza lingua) viene tradotto in La mia lingua. Vedi [Lingue](#languages).
* La **Modalità Traduzione** mostra la traduzione, la traslitterazione (per le scritture non latine), i significati
  del dizionario (con le traduzioni inverse), i sinonimi nella lingua di partenza e, quando una delle due lingue è
  l'inglese, i sinonimi della traduzione.
* La **Modalità Thesaurus** mostra i sinonimi nella stessa lingua, più i contrari per l'inglese e le definizioni,
  quando disponibili.
* Fai clic su qualsiasi parola nel popup per cercarla. Usa **←** (o Alt+Left) per tornare indietro e la puntina per
  tenere aperto il popup.
* Fai clic sul **nome della lingua** in una delle due metà del riquadro per correggere la lingua di partenza o per
  tradurre in un'altra lingua.
* Il piè di pagina indica il servizio che ha risposto (ad es. *Fonte della traduzione: Google Translate*) e contiene
  link che aprono il testo in Google Translate, Morfix (quando è coinvolto l'ebraico), Thesaurus.com (inglese) o
  Wiktionary.

<a name="languages"></a>

## Lingue

**Impostazioni → Lingue** definisce la coppia di lingue:

| Impostazione | Predefinito | Significato |
|---|---|---|
| **La mia lingua** | La lingua di visualizzazione di Windows | Tutto ciò che cerchi e che non è in La mia lingua viene tradotto in essa |
| **Traduci in** | Inglese (se La mia lingua è l'inglese, scegli qui la lingua che desideri) | Il testo in La mia lingua viene tradotto in questa lingua |
| **La lingua di Milon** | Uguale a La mia lingua | La lingua dei menu, del popup e delle impostazioni |

* **Copertura:** tutte le lingue supportate da Google Translate (circa 130). 21 lingue hanno il supporto completo:
  inglese, cinese, hindi, spagnolo, arabo, francese, bengalese, portoghese, russo, indonesiano, urdu, tedesco,
  giapponese, marathi, telugu, turco, tamil, vietnamita, coreano, italiano ed ebraico. Supporto completo significa
  rilevamento ottimizzato, un font di Windows per la scrittura e una traduzione dell'interfaccia.
* **Il rilevamento è locale e immediato:** nella maggior parte dei casi decide la scrittura (ebraico, cirillico,
  devanagari, kana…). Le lingue che condividono la stessa scrittura vengono distinte in base alle lettere tipiche e
  alle parole più comuni (`¿Dónde está?` è spagnolo). Quando il caso è incerto (una singola parola come `casa`),
  Google rileva la lingua nella stessa richiesta. Solo se il testo risulta essere nella lingua di destinazione viene
  inviato un'altra volta, nella direzione opposta.
* **Cosa ottieni per ciascuna coppia:** quando una delle due lingue è l'inglese, ottieni il dizionario completo, i
  sinonimi in entrambe le lingue e le definizioni. Le coppie senza inglese (ad es. spagnolo → giapponese) ottengono la
  traduzione e i sinonimi nella lingua di partenza. Per questi sinonimi Milon esegue una richiesta aggiuntiva verso
  l'inglese, in parallelo, così il popup non rallenta, ma la quota gratuita di Google si consuma un po' più in fretta.
  I contrari sono disponibili solo per l'inglese.
* **Da destra a sinistra:** l'ebraico, l'arabo, l'urdu, il persiano e gli altri testi da destra a sinistra vengono
  mostrati da destra a sinistra. Con l'interfaccia in ebraico, arabo o urdu, l'intero popup e la finestra delle
  impostazioni vengono rispecchiati.
* **Traduzioni dell'interfaccia:** il testo inglese è l'originale; le altre 20 lingue sono traduzioni automatiche
  (`i18n\<code>.json`) e sono aperte alla revisione. I nomi delle valute provengono da Windows e restano in inglese.
* Questa pagina è tradotta dal [README in inglese](../README.md), che è la versione di riferimento.

## Convertitore

La scheda **Convertire** funziona come i convertitori della Calcolatrice di Windows, con le stesse 13 categorie:
valuta, volume, lunghezza, peso e massa, temperatura, energia, area, velocità, tempo, potenza, dati, pressione e angolo.

* **Rilevamento automatico:** usando una scorciatoia su un numero si apre il convertitore anziché il traduttore.
  L'unità o la valuta accanto al numero viene riconosciuta dal simbolo, dal codice valuta o dal nome comune: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` e altre ancora.
  * I **prezzi** vengono convertiti nella tua valuta nazionale, e dalla valuta nazionale in USD.
  * Le **misure** vengono convertite nell'equivalente metrico/imperiale (km → miglia, °C → °F, kg → lb...).
  * **Un numero da solo** usa l'ultima categoria e le ultime unità che hai scelto, come fa la Calcolatrice.
* **Pannello:** scegli la categoria e le unità di partenza e di arrivo, digita un importo, scambia le unità e vedi il
  valore in tutte le altre unità (o nelle valute più diffuse). Fai clic su un valore per renderlo l'unità di
  destinazione. Ctrl+C o il pulsante di copia copiano il risultato.
* **Tassi in entrambe le direzioni:** il risultato mostra `1 USD = 3.3244 ILS` e l'importo mostra il contrario,
  `1 ILS = 0.3008 USD` (arrotondato a 4 decimali).
* **Tassi di cambio:** come nella Calcolatrice, si aggiornano automaticamente una volta al giorno. Fai clic su
  **Aggiorna tassi** per aggiornarli subito. Gli ultimi tassi vengono memorizzati in
  `%APPDATA%\Milon\rates.json`, quindi la conversione di valuta funziona anche offline.
* **Impostazioni → Comportamento e convertitore:** imposta la valuta nazionale (predefinita: la valuta della tua
  area geografica di Windows) e permette di disattivare il rilevamento automatico dei numeri.

## Stili del popup

Il popup mostra la parola cercata e la sua traduzione affiancate in un unico riquadro diviso.
Nel convertitore il riquadro contiene l'importo e il risultato, e il badge al centro scambia le unità.
Le frasi lunghe vengono impilate: l'originale sopra, la traduzione sotto. Le parole negli elenchi sotto il riquadro
hanno lo stesso colore della metà del riquadro a cui appartiene la loro lingua.

**Impostazioni → Stile popup** offre quattro aspetti, ciascuno in versione chiara e scura:

| Stile | Aspetto |
|---|---|
| **Ponte** (predefinito) | Due riquadri colorati, verde acqua per l'originale e viola per la traduzione, uniti da un badge a freccia |
| **Pagina del dizionario** | Toni della carta, lemmi con grazie, una cornice a doppia linea con un sottile divisore |
| **Biglietto** | La matrice di un biglietto con una perforazione tratteggiata, intagli, un timbro inclinato `EN → HE` e un'intestazione nera |
| **Classico** | Il semplice aspetto della versione 1.0: parola sopra la traduzione, niente riquadri, etichette o logo, e chip delle parole neutri |

| Ponte | Pagina del dizionario | Biglietto | Classico |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Altri screenshot:** ogni stile, vista e tema si trova in [`design/snapshots`](../design/snapshots).
  Apri `design\snapshots.html` in locale per una galleria con selettore.
* **Per rigenerarli:** esegui `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Mockup originale:** `design\popup-mockup.html`.

## Modalità scura

**Impostazioni → Tema** offre **Sistema** (predefinito), **Chiaro** o **Scuro**.
Con **Sistema**, l'app segue Windows (*Impostazioni → Personalizzazione → Colori → Scegli la modalità app predefinita*)
e cambia in tempo reale quando modifichi l'impostazione.

* **Popup:** ogni stile del popup ha la propria tavolozza chiara e scura.
* **Finestra delle impostazioni:** usa il tema nativo di Windows 11 (Fluent) di WPF con una barra del titolo scura.
* **Menu dell'area di notifica:** usa la modalità colore di sistema di WinForms.

## Come viene acquisito il testo

1. **UI Automation**: legge direttamente la selezione o la parola sotto il cursore (Word, Edge, Blocco note, la maggior parte delle app moderne), senza effetti collaterali.
   Legge anche il testo di link, pulsanti ed etichette. I browser (Chrome, Edge, Firefox, app Electron) creano i
   propri dati di accessibilità solo alla prima richiesta, quindi se un browser non ha ancora nulla, Milon chiede di
   nuovo dopo un istante.
2. **Ctrl+C** (scorciatoia da tastiera): copia la selezione, poi ripristina gli appunti. Questo passaggio viene saltato nei terminali, dove Ctrl+C interromperebbe il programma in esecuzione.
3. **OCR** (facoltativo, attivo per impostazione predefinita): legge la parola dallo schermo con l'OCR integrato di
   Windows, eseguito sul dispositivo, per il testo nelle immagini, nei PDF scansionati e nelle app che non espongono
   il proprio testo. La porzione di schermo intorno al cursore viene catturata nel momento in cui premi la scorciatoia
   e conservata solo in memoria. L'OCR viene eseguito solo quando i passaggi precedenti non trovano nulla e richiede
   circa 10–50 ms. Legge le lingue per cui è installato l'OCR di Windows (inglese e la maggior parte delle lingue
   europee, russo, cinese, giapponese, coreano…); Windows non ha l'OCR per l'ebraico, il thai o le scritture indiane,
   e il testo che Windows non riesce a leggere viene ignorato anziché indovinato.
4. **Doppio clic** (solo scorciatoia del mouse, facoltativo): seleziona la parola sotto il cursore, poi la copia. Questo passaggio viene saltato su pulsanti, link (compreso il testo all'interno di un link), elementi di elenco e in Esplora file.

Quando non viene trovato nulla, una riga che descrive cosa c'era sotto il cursore (mai il suo testo) viene scritta in `error.log`, per aiutare a diagnosticare le app che Milon non riesce a leggere.

<a name="data-sources"></a>

## Origini dei dati

* Traduzione, dizionario, sinonimi e definizioni provengono dall'endpoint web di Google Translate (gratuito, senza chiave).
* I sinonimi e i contrari inglesi aggiuntivi provengono da [Datamuse](https://www.datamuse.com/api/) (gratuito, senza chiave).
* I sinonimi nelle altre lingue vengono ricavati dalle parole che condividono significati inglesi con la parola cercata
  (la Modalità Thesaurus espande la ricerca anche attraverso i primi due significati inglesi).
* I tassi di cambio provengono da [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, gratuito, senza chiave, aggiornato ogni giorno).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) è la fonte di riserva.
  I fattori di conversione delle unità sono integrati e corrispondono a quelli della Calcolatrice di Windows.

### Quando Google Translate limita le richieste

L'endpoint web gratuito di Google non è ufficiale e rallenta gli indirizzi IP molto attivi (gli uffici spesso ne condividono uno), quindi il suo limite non può essere aumentato.
Le [quote di Cloud Translation](https://cloud.google.com/translate/quotas) si applicano solo alla Cloud Translation API a pagamento basata su chiave,
che non dispone di dati di dizionario né di sinonimi. Milon gestisce invece il limite in questo modo:

* **Cache:** le ricerche vengono memorizzate in `%APPDATA%\Milon\cache.json` (fino a 1.500 voci, 30 giorni), così le
  parole ripetute non interrogano di nuovo Google. La Modalità Thesaurus esegue al massimo 3 richieste per parola.
* **Pausa:** dopo un rifiuto di Google, Milon smette di interrogarlo per 2 minuti (raddoppiando fino a 30 minuti finché continua a rifiutare).
* **Fonti di riserva**, usate automaticamente in questo ordine:
  1. **Azure Translator**, se aggiungi la tua chiave in **Impostazioni → Fonti di traduzione**.
     Il livello gratuito F0 include 2 milioni di caratteri al mese. Traduce tutte le lingue; le ricerche nel
     dizionario funzionano tra l'inglese e circa 50 lingue. Puoi anche rendere Azure la fonte principale.
  2. **[Wiktionary](https://en.wiktionary.org)** tramite [freedictionaryapi.com](https://freedictionaryapi.com)
     (gratuito, senza chiave, 1.000 richieste all'ora) per singole parole e frasi brevi quando una delle due lingue è
     l'inglese: significati inglesi di parole in altre lingue, e definizioni, sinonimi e traduzioni in inglese. Le
     parole flesse (ad es. `casas`) vengono cercate in base alla loro forma base.
     I contenuti di Wiktionary sono rilasciati con licenza [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); il popup rimanda alla pagina di origine.
  3. **[MyMemory](https://mymemory.translated.net)** (gratuito, senza chiave) per le frasi, per le coppie senza
     inglese e per le parole che Wiktionary non riesce a tradurre. Consente 5.000 caratteri al giorno, oppure 50.000
     se inserisci un indirizzo e-mail nelle impostazioni.
* Il piè di pagina del popup indica quale fonte ha risposto (ad es. *Fonti di traduzione: Wiktionary · MyMemory*). Ricevi un errore solo se tutte le fonti falliscono.

#### Ottenere una chiave gratuita di Azure Translator

1. Nel [portale di Azure](https://portal.azure.com), scegli **Crea una risorsa → Translator**.
2. Seleziona il piano tariffario **Free F0** e un'area geografica (o Global).
3. Apri la pagina **Chiavi ed endpoint** della risorsa e copia **Key 1** e **Location/Region**.
4. Incollali in **Impostazioni → Fonti di traduzione** e fai clic su **Verifica chiave**.

La chiave viene archiviata crittografata per il tuo utente Windows (DPAPI), non come testo in chiaro.

## Compilazione dal codice sorgente

Richiede .NET 10 SDK su Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** controlla le tabelle delle stringhe dell'interfaccia, pubblica un `Milon.exe`
  autonomo in un unico file, esegue l'autotest offline e compila l'MSI.
  L'MSI viene compilato con [WiX Toolset](https://wixtoolset.org) v5, che `dotnet build` scarica automaticamente.
  I sorgenti del programma di installazione si trovano in `installer\`. L'icona dell'app `assets\Milon.ico` viene
  disegnata da `IconFactory.cs`; dopo aver modificato il design, ricreala con
  `Milon.exe --export-icon assets\Milon.ico` (oppure eliminala ed esegui di nuovo lo script).
* **CI:** GitHub Actions compila l'MSI a ogni push su `main` (vedi `.github/workflows/ci.yml`).
* **Pubblicazione di una release:** aumenta `<Version>` in `Milon.csproj`, aggiorna `CHANGELOG.md`, `README.md` e i
  README tradotti in `README\`, compila, poi esegui `gh release create vX.Y dist\Milon-X.Y-x64.msi`. Gli MSI più
  recenti aggiornano sul posto le installazioni precedenti.
* **Autotest:** esegue anche il rendering fuori schermo di ogni stile del popup, nonché del popup e di ogni scheda
  delle impostazioni in tutte le 21 lingue dell'interfaccia (verificando che nulla venga tagliato e che i selettori
  delle unità del convertitore siano allineati). `--snapshots <folder>` li salva come PNG.
* **Stringhe dell'interfaccia:** il testo visibile all'utente è scritto in inglese all'interno di `L.T("…")` /
  `L.F("…", args)` (vedi `Localization.cs`). Dopo aver aggiunto o modificato delle stringhe, esegui
  `./i18n/Update-Strings.ps1 -Translate`: aggiorna il catalogo inglese (`i18n\en.json`) e traduce automaticamente le
  nuove stringhe nelle altre 20 lingue (contrassegnate con `"reviewed": false`).
  Senza `-Translate` segnala soltanto ciò che manca; `-Check` fa fallire la compilazione quando una tabella non è aggiornata.

### File

* **Log dell'autotest:** `%APPDATA%\Milon\selftest.log` (aggiungi `--offline` per saltare i controlli di rete).
* **Impostazioni ed errori:** `%APPDATA%\Milon\settings.json` ed `error.log` nella stessa cartella.
* **Cache delle ricerche:** `%APPDATA%\Milon\cache.json`. Può essere eliminata senza problemi.
* **Aggiornamento da Instant Translator:** le impostazioni della vecchia cartella `%APPDATA%\InstantTranslator` vengono copiate al primo avvio.

## Limitazioni note

* Le app eseguite come amministratore non possono essere lette a meno che anche Milon non venga eseguito come amministratore.
* Il testo nelle scritture senza OCR di Windows (ebraico, thai, scritture indiane…) non può essere letto all'interno di immagini e PDF composti solo da immagini.
* Il riconoscimento delle unità copre i simboli comuni, i codici valuta e le grafie delle unità. Per tutto ciò che non viene riconosciuto, usa gli elenchi a discesa.
* Le coppie senza inglese non hanno voci di dizionario (Google non le fornisce) e, quando Google limita le richieste,
  ottengono solo una traduzione di MyMemory.
* Le traduzioni dell'interfaccia diverse dall'inglese sono automatiche; le correzioni sono benvenute.

## Roadmap

* Programma di installazione firmato digitalmente

## Licenza

[MIT](../LICENSE). Milon invia il testo che cerchi a Google Translate e Datamuse (e, quando necessario, ad Azure
Translator, freedictionaryapi.com e MyMemory), e scarica i tassi di cambio dai servizi elencati in
[Origini dei dati](#data-sources). Si applicano i termini di questi servizi. I dati di dizionario provenienti da
Wiktionary sono concessi in licenza con CC BY-SA 4.0.
