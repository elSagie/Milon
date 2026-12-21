# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français** · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (« dictionnaire » en hébreu) est un petit utilitaire Windows qui se loge dans la zone de notification. D'un
simple clic, il traduit entre **deux langues quelconques**, affiche un **dictionnaire des synonymes** et **convertit**
prix et mesures, comme la Calculatrice Windows. Son interface est disponible en 21 langues.

Version actuelle : **2.2.2** (voir le [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Fenêtre contextuelle de Milon : « happy » traduit en hébreu, style Pont" width="440">

## Installation

Téléchargez le dernier **Milon-x.y-x64.msi** depuis la page [Releases](https://github.com/elSagie/Milon/releases) et exécutez-le.

* **Ni droits d'administrateur ni .NET requis :** l'installation se fait pour l'utilisateur courant dans `%LocalAppData%\Programs\Milon`, avec un raccourci dans le menu Démarrer.
* **SmartScreen :** le programme d'installation n'est pas encore signé numériquement. Si Windows SmartScreen affiche un avertissement, choisissez **Informations complémentaires → Exécuter quand même**.
* **Désinstallation :** passez par **Paramètres → Applications → Applications installées → Milon**. Cela supprime aussi l'entrée *Démarrer avec Windows*.

### Configuration requise

* **Windows :** Windows 10 version 1809 ou ultérieure, ou Windows 11, sur un PC x64 ou ARM64.
* **.NET :** rien à installer. Les programmes d'installation et la version du Microsoft Store incluent le runtime .NET 10. Seule la compilation à partir des sources nécessite le SDK .NET 10.
* **Connexion Internet :** pour les traductions, les synonymes et les taux de change. Le convertisseur fonctionne aussi hors connexion, avec les derniers taux téléchargés.
* **Facultatif :** la lecture du texte à l'écran (OCR) et les suggestions d'orthographe utilisent la prise en charge intégrée de Windows pour les langues ajoutées dans les paramètres de langue de Windows.

## Utilisation

| Action | Raccourci par défaut |
|---|---|
| Traduire le texte sélectionné | **Ctrl+F10** |
| Dictionnaire des synonymes (même langue) pour le texte sélectionné | **Ctrl+F11** |
| Traduire le mot sous la souris | **Ctrl+clic droit** |
| Dictionnaire des synonymes pour le mot sous la souris | **Ctrl+Shift+clic droit** |
| Convertir un nombre, un prix ou une mesure | Les mêmes raccourcis, par ex. sur `$25`, `100 ₪`, `5 km`, `72°F` |
| Recherche manuelle | Clic gauche sur l'icône de la zone de notification, saisissez le mot dans le cadre, appuyez sur Entrée |
| Convertisseur | Icône de la zone de notification → **Convertisseur…**, ou l'onglet **Convertir** de la fenêtre contextuelle |

Les quatre raccourcis peuvent être modifiés (ou désactivés) dans **Paramètres** (icône de la zone de notification →
Paramètres…, ou la roue dentée de la fenêtre contextuelle). Les paramètres comportent quatre onglets :
**Langues et raccourcis**, **Comportement et convertisseur**, **Sources de traduction** et **À propos** (version, liens,
sources de données et informations système à copier dans un rapport de bogue).

* Le sens de traduction est automatique : le texte rédigé dans **Ma langue** est traduit dans l'**Autre langue**, et le
  texte dans l'Autre langue (ou dans toute autre langue) est traduit dans Ma langue. Voir [Langues](#languages).
* Le **mode Traduire** affiche la traduction, la translittération (pour les écritures non latines), les sens du
  dictionnaire (avec leurs rétrotraductions), les synonymes dans la langue source et, lorsque l'anglais est l'une des
  deux langues, les synonymes de la traduction.
* Le **mode Thésaurus** affiche les synonymes dans la même langue, ainsi que les antonymes pour l'anglais et les
  définitions lorsqu'elles sont disponibles.
* Cliquez sur n'importe quel mot de la fenêtre contextuelle pour le rechercher. Utilisez **←** (ou Alt+Gauche) pour
  revenir en arrière, et l'épingle pour garder la fenêtre ouverte.
* Cliquez sur le **nom de la langue** dans l'une ou l'autre moitié du cadre pour corriger la langue source ou traduire
  dans une autre langue.
* Le pied de la fenêtre indique le service qui a répondu (par ex. *Source de traduction : Google Translate*) et propose
  des liens qui ouvrent le texte dans Google Translate, Morfix (lorsque l'hébreu est concerné), Thesaurus.com (anglais)
  ou Wiktionary.

<a name="languages"></a>

## Langues

**Paramètres → Langues** définit la paire de langues :

| Paramètre | Valeur par défaut | Signification |
|---|---|---|
| **Ma langue** | La langue d'affichage de Windows | Tout ce que vous recherchez dans une autre langue que Ma langue est traduit dans celle-ci |
| **Traduire en** | Anglais (si Ma langue est l'anglais, choisissez ici la langue souhaitée) | Le texte dans Ma langue est traduit dans cette langue |
| **La langue de Milon** | Identique à Ma langue | La langue des menus, de la fenêtre contextuelle et des paramètres |

* **Couverture :** toutes les langues prises en charge par Google Translate (environ 130). 21 langues bénéficient d'une
  prise en charge complète : anglais, chinois, hindi, espagnol, arabe, français, bengali, portugais, russe, indonésien,
  ourdou, allemand, japonais, marathi, télougou, turc, tamoul, vietnamien, coréen, italien et hébreu. La prise en charge
  complète comprend une détection affinée, une police Windows adaptée à l'écriture et une interface traduite.
* **La détection est locale et instantanée :** l'écriture (hébreu, cyrillique, devanagari, kana…) tranche dans la
  plupart des cas. Les langues qui partagent une même écriture sont distinguées par leurs lettres caractéristiques et
  leurs mots les plus courants (`¿Dónde está?` est de l'espagnol). En cas de doute (un mot isolé comme `casa`), Google
  détecte la langue dans la même requête. Ce n'est que si le texte s'avère être dans la langue cible qu'il est renvoyé
  une seconde fois, dans l'autre sens.
* **Ce que vous obtenez selon la paire :** lorsque l'anglais est l'une des deux langues, vous disposez du dictionnaire
  complet, des synonymes des deux côtés et des définitions. Les paires sans anglais (par ex. espagnol → japonais)
  obtiennent la traduction et les synonymes dans la langue source. Pour ces synonymes, Milon envoie une requête
  supplémentaire vers l'anglais, en parallèle : la fenêtre n'est donc pas plus lente, mais le quota gratuit de Google
  s'épuise un peu plus vite. Les antonymes ne sont disponibles qu'en anglais.
* **De droite à gauche :** l'hébreu, l'arabe, l'ourdou, le persan et les autres textes s'écrivant de droite à gauche
  s'affichent de droite à gauche. Avec une interface en hébreu, en arabe ou en ourdou, toute la fenêtre contextuelle et
  la fenêtre des paramètres sont inversées en miroir.
* **Traductions de l'interface :** le texte anglais sert de référence ; les 20 autres langues sont des traductions
  automatiques (`i18n\<code>.json`) ouvertes à la relecture. Les noms des devises proviennent de Windows et restent en
  anglais.
* Cette page est traduite à partir du [README en anglais](../README.md), qui fait office de version de référence.

## Convertisseur

L'onglet **Convertir** fonctionne comme les convertisseurs de la Calculatrice Windows, avec les mêmes 13 catégories :
Devise, Volume, Longueur, Poids et masse, Température, Énergie, Surface, Vitesse, Heure, Puissance, Données, Pression
et Angle.

* **Détection automatique :** utiliser un raccourci sur un nombre ouvre le convertisseur au lieu du traducteur.
  L'unité ou la devise accolée au nombre est reconnue par son symbole, son code de devise ou son nom courant : `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` et bien d'autres.
  * Les **prix** sont convertis dans votre devise locale, et de la devise locale vers l'USD.
  * Les **mesures** sont converties dans leur équivalent métrique/impérial (km → miles, °C → °F, kg → lb...).
  * **Un nombre seul** utilise la dernière catégorie et les dernières unités choisies, comme le fait la Calculatrice.
* **Panneau :** choisissez la catégorie ainsi que les unités de départ et d'arrivée, saisissez un montant, intervertissez
  les unités et consultez la valeur dans toutes les autres unités (ou dans les devises les plus courantes). Cliquez sur
  une valeur pour en faire l'unité cible. Ctrl+C ou le bouton de copie copie le résultat.
* **Taux dans les deux sens :** le résultat affiche `1 USD = 3.3244 ILS` et le montant affiche l'inverse,
  `1 ILS = 0.3008 USD` (arrondi à 4 décimales).
* **Taux de change :** comme dans la Calculatrice, ils se mettent à jour automatiquement une fois par jour. Cliquez sur
  **Mettre à jour les taux** pour les actualiser immédiatement. Les derniers taux sont mis en cache dans
  `%APPDATA%\Milon\rates.json`, si bien que la conversion de devises fonctionne aussi hors connexion.
* **Paramètres → Comportement et convertisseur :** définit la devise locale (par défaut, celle de votre région Windows)
  et permet de désactiver la détection automatique des nombres.

## Styles de fenêtre contextuelle

La fenêtre contextuelle affiche le mot recherché et sa traduction côte à côte, dans un même cadre divisé en deux.
Dans le convertisseur, le cadre contient le montant et le résultat, et le badge central intervertit les unités.
Les phrases longues sont empilées : la source en haut, la traduction en dessous. Les mots des listes situées sous le
cadre prennent la couleur de la moitié du cadre correspondant à leur langue.

**Paramètres → Style de fenêtre contextuelle** propose quatre apparences, chacune en version claire et sombre :

| Style | Apparence |
|---|---|
| **Pont** (par défaut) | Deux tuiles colorées, bleu canard pour la source et violet pour la cible, reliées par un badge en forme de flèche |
| **Page de dictionnaire** | Tons papier, mots-vedettes à empattements, cadre à double filet avec un fin séparateur |
| **Billet** | Un talon de billet avec une perforation en pointillés, des encoches, un tampon `EN → HE` incliné et un en-tête noir |
| **Classique** | L'apparence sobre de la version 1.0 : le mot au-dessus de la traduction, sans tuiles, étiquettes ni logo, avec des pastilles de mots neutres |

| Pont | Page de dictionnaire | Billet | Classique |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Plus de captures d'écran :** tous les styles, vues et thèmes se trouvent dans [`design/snapshots`](../design/snapshots).
  Ouvrez `design\snapshots.html` en local pour une galerie permettant de passer de l'un à l'autre.
* **Pour les régénérer :** exécutez `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Maquette d'origine :** `design\popup-mockup.html`.

## Mode sombre

**Paramètres → Thème** propose **Système** (par défaut), **Clair** ou **Sombre**.
Avec **Système**, l'application suit Windows (*Paramètres → Personnalisation → Couleurs → Choisir votre mode d'application par défaut*)
et bascule en direct dès que vous le modifiez.

* **Fenêtre contextuelle :** chaque style possède sa propre palette claire et sombre.
* **Fenêtre des paramètres :** utilise le thème natif Windows 11 (Fluent) de WPF, avec une barre de titre sombre.
* **Menu de la zone de notification :** utilise le mode de couleur système de WinForms.

## Comment le texte est capturé

1. **UI Automation** : lit directement la sélection ou le mot sous le curseur (Word, Edge, Bloc-notes, la plupart des applications modernes), sans aucun effet secondaire.
   Il lit aussi le texte des liens, des boutons et des étiquettes. Les navigateurs (Chrome, Edge, Firefox, applications
   Electron) ne construisent leurs données d'accessibilité qu'à la première demande : si un navigateur n'a encore rien à
   fournir, Milon redemande un instant plus tard.
2. **Ctrl+C** (raccourci clavier) : copie la sélection, puis restaure votre presse-papiers. Cette étape est ignorée dans les terminaux, où Ctrl+C interromprait le programme en cours d'exécution.
3. **OCR** (facultatif, activé par défaut) : lit le mot à l'écran grâce à l'OCR intégré de Windows, exécuté sur
   l'appareil, pour le texte contenu dans des images, des PDF numérisés et des applications qui n'exposent pas leur
   texte. La zone de l'écran autour du curseur est capturée au moment où vous appuyez sur le raccourci et conservée
   uniquement en mémoire. L'OCR n'intervient que si les étapes précédentes n'ont rien trouvé et prend environ 10 à 50 ms.
   Il lit les langues dont l'OCR Windows est installé (l'anglais et la plupart des langues européennes, le russe, le
   chinois, le japonais, le coréen…) ; Windows ne dispose d'aucun OCR pour l'hébreu, le thaï ou les écritures indiennes,
   et le texte que Windows ne sait pas lire est ignoré plutôt que deviné.
4. **Double-clic** (raccourci souris uniquement, facultatif) : sélectionne le mot sous le curseur, puis le copie. Cette étape est ignorée sur les boutons, les liens (y compris le texte à l'intérieur d'un lien), les éléments de liste et dans l'Explorateur.

Lorsque rien n'est trouvé, une ligne décrivant ce qui se trouvait sous le curseur (jamais son texte) est écrite dans `error.log`, afin d'aider à diagnostiquer les applications que Milon ne parvient pas à lire.

<a name="data-sources"></a>

## Sources de données

* La traduction, le dictionnaire, les synonymes et les définitions proviennent du point de terminaison web de Google Translate (gratuit, sans clé).
* Les synonymes et antonymes anglais supplémentaires proviennent de [Datamuse](https://www.datamuse.com/api/) (gratuit, sans clé).
* Les synonymes dans les autres langues sont déduits des mots qui partagent des sens anglais avec le mot recherché
  (le mode Thésaurus élargit aussi la recherche à partir des deux principaux sens anglais).
* Les taux de change proviennent d'[ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, gratuit, sans clé, mis à jour quotidiennement).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) sert de solution de repli.
  Les facteurs de conversion des unités sont intégrés et correspondent à ceux de la Calculatrice Windows.

### Lorsque Google Translate limite les requêtes

Le point de terminaison web gratuit de Google n'est pas officiel et bride les adresses IP très sollicitées (les bureaux en partagent souvent une seule) : sa limite ne peut donc pas être relevée.
Les [quotas de Cloud Translation](https://cloud.google.com/translate/quotas) ne s'appliquent qu'à l'API Cloud Translation payante, fondée sur une clé,
qui ne fournit ni données de dictionnaire ni synonymes. Milon gère donc lui-même cette limite :

* **Cache :** les recherches sont mémorisées dans `%APPDATA%\Milon\cache.json` (jusqu'à 1 500 entrées, pendant 30 jours),
  si bien que les mots répétés ne sollicitent pas Google une nouvelle fois. Le mode Thésaurus effectue au plus 3 requêtes par mot.
* **Temporisation :** après un refus de Google, Milon cesse de l'interroger pendant 2 minutes (durée doublée à chaque nouveau refus, jusqu'à 30 minutes).
* **Sources de secours**, utilisées automatiquement dans cet ordre :
  1. **Azure Translator**, si vous ajoutez votre propre clé dans **Paramètres → Sources de traduction**.
     Le niveau gratuit F0 comprend 2 millions de caractères par mois. Il traduit toutes les langues ; les recherches
     dans le dictionnaire fonctionnent entre l'anglais et une cinquantaine de langues. Vous pouvez aussi faire d'Azure la
     source principale.
  2. **[Wiktionary](https://en.wiktionary.org)** via [freedictionaryapi.com](https://freedictionaryapi.com) (gratuit, sans clé,
     1 000 requêtes par heure) pour les mots isolés et les expressions courtes lorsque l'anglais est l'une des deux
     langues : sens anglais des mots d'autres langues, ainsi que définitions, synonymes et traductions en anglais. Les
     mots fléchis (par ex. `casas`) sont recherchés sous leur forme de base.
     Le contenu de Wiktionary est sous licence [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) ; la fenêtre contextuelle renvoie vers la page source.
  3. **[MyMemory](https://mymemory.translated.net)** (gratuit, sans clé) pour les phrases, pour les paires sans anglais
     et pour les mots que Wiktionary ne sait pas traduire. Il autorise 5 000 caractères par jour, ou 50 000 si vous
     saisissez une adresse e-mail dans les paramètres.
* Le pied de la fenêtre contextuelle indique la source qui a répondu (par ex. *Sources de traduction : Wiktionary · MyMemory*). Vous n'obtenez une erreur que si toutes les sources échouent.

#### Obtenir une clé Azure Translator gratuite

1. Dans le [portail Azure](https://portal.azure.com), choisissez **Créer une ressource → Translator**.
2. Sélectionnez le niveau tarifaire **Free F0** et une région (ou Global).
3. Ouvrez la page **Clés et point de terminaison** de la ressource et copiez **Clé 1** ainsi que l'**Emplacement/Région**.
4. Collez-les dans **Paramètres → Sources de traduction** et cliquez sur **Tester la clé**.

La clé est stockée chiffrée pour votre utilisateur Windows (DPAPI), et non en texte clair.

## Compiler à partir des sources

Nécessite le SDK .NET 10 sous Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1` :** vérifie les tables de chaînes de l'interface, publie un `Milon.exe` autonome en fichier
  unique, exécute l'autotest hors connexion et compile le MSI.
  Le MSI est compilé avec [WiX Toolset](https://wixtoolset.org) v5, que `dotnet build` télécharge automatiquement.
  Les sources du programme d'installation se trouvent dans `installer\`. L'icône de l'application `assets\Milon.ico` est
  dessinée par `IconFactory.cs` ; après avoir modifié le design, recréez-la avec `Milon.exe --export-icon assets\Milon.ico`
  (ou supprimez-la et relancez le script).
* **CI :** GitHub Actions compile le MSI à chaque push sur `main` (voir `.github/workflows/ci.yml`).
* **Publication d'une version :** incrémentez `<Version>` dans `Milon.csproj`, mettez à jour `CHANGELOG.md`, `README.md` et
  les README traduits dans `README\`, compilez, puis exécutez `gh release create vX.Y dist\Milon-X.Y-x64.msi`. Les MSI
  plus récents mettent à niveau les installations plus anciennes sur place.
* **Autotest :** génère aussi hors écran le rendu de chaque style de fenêtre contextuelle, ainsi que celui de la fenêtre
  contextuelle et de chaque onglet des paramètres dans les 21 langues de l'interface (en vérifiant que rien n'est tronqué
  et que les sélecteurs d'unités du convertisseur sont alignés). `--snapshots <folder>` les enregistre au format PNG.
* **Chaînes de l'interface :** le texte visible par l'utilisateur est écrit en anglais dans `L.T("…")` / `L.F("…", args)`
  (voir `Localization.cs`). Après avoir ajouté ou modifié des chaînes, exécutez `./i18n/Update-Strings.ps1 -Translate` :
  ce script met à jour le catalogue anglais (`i18n\en.json`) et traduit automatiquement les nouvelles chaînes dans les
  20 autres langues (marquées `"reviewed": false`). Sans `-Translate`, il se contente de signaler ce qui manque ;
  `-Check` fait échouer la compilation lorsqu'une table n'est pas à jour.

### Fichiers

* **Journal de l'autotest :** `%APPDATA%\Milon\selftest.log` (ajoutez `--offline` pour ignorer les vérifications réseau).
* **Paramètres et erreurs :** `%APPDATA%\Milon\settings.json` et `error.log` dans le même dossier.
* **Cache des recherches :** `%APPDATA%\Milon\cache.json`. Vous pouvez le supprimer sans risque.
* **Mise à niveau depuis Instant Translator :** les paramètres de l'ancien dossier `%APPDATA%\InstantTranslator` sont copiés au premier démarrage.

## Limitations connues

* Les applications exécutées en tant qu'administrateur ne peuvent pas être lues, sauf si Milon s'exécute lui aussi en tant qu'administrateur.
* Le texte dans des écritures sans OCR Windows (hébreu, thaï, écritures indiennes…) ne peut pas être lu dans les images ni dans les PDF composés uniquement d'images.
* La reconnaissance des unités couvre les symboles courants, les codes de devise et les graphies des unités. Utilisez les listes déroulantes pour tout ce qu'elle ne reconnaît pas.
* Les paires sans anglais n'ont pas d'entrées de dictionnaire (Google ne les fournit pas) et, lorsque Google limite les
  requêtes, seulement une traduction MyMemory.
* Les traductions de l'interface autres que l'anglais sont automatiques ; les corrections sont les bienvenues.

## Feuille de route

* Programme d'installation signé numériquement

## Licence

[MIT](../LICENSE). Milon envoie le texte que vous recherchez à Google Translate et à Datamuse (et, si nécessaire, à Azure Translator,
freedictionaryapi.com et MyMemory), et télécharge les taux de change auprès des services énumérés dans [Sources de données](#data-sources).
Les conditions propres à ces services s'appliquent. Les données de dictionnaire issues de Wiktionary sont sous licence CC BY-SA 4.0.
