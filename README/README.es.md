# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** («diccionario» en hebreo) es una pequeña utilidad para la bandeja del sistema de Windows. Traduce entre
**dos idiomas cualesquiera** con un clic, muestra un **diccionario de sinónimos** y **convierte** precios y medidas como
la Calculadora de Windows. Su interfaz está disponible en 21 idiomas.

Versión actual: **2.2.2** (consulte el [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Ventana emergente de Milon: «happy» traducido al hebreo, estilo Puente" width="440">

## Instalación

Descargue el último **Milon-x.y-x64.msi** desde la página de [versiones](https://github.com/elSagie/Milon/releases) y ejecútelo.

* **No requiere permisos de administrador ni .NET:** se instala para el usuario actual en `%LocalAppData%\Programs\Milon`, con un acceso directo en el menú Inicio.
* **SmartScreen:** el instalador aún no está firmado digitalmente. Si Windows SmartScreen muestra una advertencia, elija **Más información → Ejecutar de todas formas**.
* **Desinstalación:** use **Configuración → Aplicaciones → Aplicaciones instaladas → Milon**. Esto también elimina la entrada *Iniciar con Windows*.

### Requisitos

* **Windows:** Windows 10 versión 1809 o posterior, o Windows 11, en un PC x64 o ARM64.
* **.NET:** no hay que instalar nada. Los instaladores y la versión de Microsoft Store incluyen el runtime de .NET 10. Solo para compilar desde el código fuente se necesita el SDK de .NET 10.
* **Conexión a Internet:** para las traducciones, los sinónimos y los tipos de cambio. El conversor también funciona sin conexión, con los últimos tipos descargados.
* **Opcional:** la lectura de texto en pantalla (OCR) y las sugerencias ortográficas usan la compatibilidad integrada de Windows con los idiomas añadidos en la configuración de idioma de Windows.

## Uso

| Acción | Atajo predeterminado |
|---|---|
| Traducir el texto seleccionado | **Ctrl+F10** |
| Diccionario de sinónimos (mismo idioma) para el texto seleccionado | **Ctrl+F11** |
| Traducir la palabra bajo el puntero | **Ctrl+clic derecho** |
| Diccionario de sinónimos para la palabra bajo el puntero | **Ctrl+Shift+clic derecho** |
| Convertir un número, precio o medida | Los mismos atajos sobre, p. ej., `$25`, `100 ₪`, `5 km`, `72°F` |
| Búsqueda manual | Haga clic izquierdo en el icono de la bandeja, escriba la palabra en el marco y pulse Enter |
| Convertidor | Icono de la bandeja → **Convertidor…**, o la pestaña **Convertir** de la ventana emergente |

Los cuatro atajos se pueden cambiar (o desactivar) en **Configuración** (icono de la bandeja → Configuración…, o el
engranaje de la ventana emergente). La configuración tiene cuatro pestañas: **Idiomas y atajos**,
**Comportamiento y convertidor**, **Fuentes de traducción** y **Acerca de** (versión, enlaces, fuentes de datos y
detalles del sistema para copiar en un informe de errores).

* La dirección es automática: el texto en **Mi idioma** se traduce al **Otro idioma**, y el texto en el Otro idioma
  (o en cualquier tercer idioma), a Mi idioma. Consulte [Idiomas](#languages).
* El **modo Traducir** muestra la traducción, la transliteración (para escrituras no latinas), las acepciones del
  diccionario (con traducciones inversas), los sinónimos en el idioma de origen y, cuando uno de los dos idiomas es el
  inglés, los sinónimos de la traducción.
* El **modo Tesauro** muestra sinónimos en el mismo idioma, además de antónimos para el inglés y definiciones cuando
  están disponibles.
* Haga clic en cualquier palabra de la ventana emergente para buscarla. Use **←** (o Alt+Izquierda) para volver atrás y
  la chincheta para mantener la ventana abierta.
* Haga clic en el **nombre del idioma** en cualquiera de las dos mitades del marco para corregir el idioma de origen o
  traducir a otro idioma.
* El pie indica el servicio que respondió (p. ej., *Fuente de traducción: Google Translate*) e incluye enlaces que abren
  el texto en Google Translate, Morfix (cuando interviene el hebreo), Thesaurus.com (inglés) o Wiktionary.

<a name="languages"></a>

## Idiomas

**Configuración → Idiomas** establece el par de idiomas:

| Ajuste | Valor predeterminado | Significado |
|---|---|---|
| **Mi idioma** | El idioma de visualización de Windows | Todo lo que busque que no esté en Mi idioma se traduce a él |
| **Traducir a** | Inglés (si Mi idioma es el inglés, elija aquí el idioma que desee) | El texto en Mi idioma se traduce a este idioma |
| **Idioma de Milon** | El mismo que Mi idioma | El idioma de los menús, la ventana emergente y la configuración |

* **Cobertura:** todos los idiomas que admite Google Translate (~130). 21 idiomas tienen compatibilidad completa: inglés,
  chino, hindi, español, árabe, francés, bengalí, portugués, ruso, indonesio, urdu, alemán, japonés, maratí, telugu,
  turco, tamil, vietnamita, coreano, italiano y hebreo. La compatibilidad completa incluye una detección ajustada, una
  fuente de Windows para la escritura y una traducción de la interfaz.
* **La detección es local e instantánea:** la escritura (hebrea, cirílica, devanagari, kana…) resuelve la mayoría de los
  casos. Los idiomas que comparten escritura se distinguen por sus letras típicas y sus palabras más frecuentes
  (`¿Dónde está?` es español). Cuando no está claro (una sola palabra como `casa`), Google detecta el idioma en la
  misma solicitud. Solo si resulta que el texto está en el idioma de destino se envía una vez más, en sentido contrario.
* **Qué se obtiene en cada par:** con el inglés en uno de los lados, se obtiene el diccionario completo, sinónimos en
  ambos lados y definiciones. Los pares sin inglés (p. ej., español → japonés) obtienen la traducción y los sinónimos
  en el idioma de origen. Para esos sinónimos, Milon hace una solicitud adicional al inglés, en paralelo, de modo que
  la ventana emergente no es más lenta, aunque consume la cuota gratuita de Google algo más deprisa. Los antónimos
  solo están disponibles en inglés.
* **De derecha a izquierda:** el hebreo, el árabe, el urdu, el persa y otros textos de derecha a izquierda se muestran
  en ese sentido. Con la interfaz en hebreo, árabe o urdu, toda la ventana emergente y la ventana de configuración se
  muestran en espejo.
* **Traducciones de la interfaz:** el texto en inglés es el original; los otros 20 idiomas son traducciones automáticas
  (`i18n\<code>.json`) y están abiertos a revisión. Los nombres de las monedas proceden de Windows y se mantienen en
  inglés.
* Esta página está traducida del [README en inglés](../README.md), que es la versión de referencia.

## Convertidor

La pestaña **Convertir** funciona como los convertidores de la Calculadora de Windows, con las mismas 13 categorías:
Moneda, Volumen, Longitud, Peso y masa, Temperatura, Energía, Área, Velocidad, Tiempo, Potencia, Datos, Presión y Ángulo.

* **Detección automática:** al usar un atajo sobre un número, se abre el convertidor en lugar del traductor.
  Se reconoce la unidad o la moneda que acompaña al número por su símbolo, código de moneda o nombre habitual: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` y más.
  * Los **precios** se convierten a su moneda local, y de la moneda local a USD.
  * Las **medidas** se convierten a su equivalente métrico o imperial (km → millas, °C → °F, kg → lb...).
  * **Un número sin unidad** usa la última categoría y las últimas unidades elegidas, como hace la Calculadora.
* **Panel:** elija la categoría y las unidades de origen y destino, escriba una cantidad, intercambie las unidades y vea
  el valor en todas las demás unidades (o en las monedas más comunes). Haga clic en un valor para convertirlo en la
  unidad de destino. Ctrl+C o el botón de copiar copian el resultado.
* **Tipos en ambos sentidos:** el resultado muestra `1 USD = 3.3244 ILS` y la cantidad muestra el inverso,
  `1 ILS = 0.3008 USD` (redondeado a 4 decimales).
* **Tipos de cambio:** como en la Calculadora, se actualizan automáticamente una vez al día. Haga clic en
  **Actualizar tipos de cambio** para actualizarlos ahora. Los últimos tipos se guardan en caché en
  `%APPDATA%\Milon\rates.json`, por lo que la conversión de monedas también funciona sin conexión.
* **Configuración → Comportamiento y convertidor:** establece la moneda local (de forma predeterminada, la moneda de su
  región de Windows) y permite desactivar la detección automática de números.

## Estilos de la ventana emergente

La ventana emergente muestra la palabra buscada y su traducción una junto a otra en un único marco dividido.
En el convertidor, el marco contiene la cantidad y el resultado, y la insignia central intercambia las unidades.
Las frases largas se apilan: el original arriba y la traducción debajo. Las palabras de las listas situadas bajo el
marco se colorean como la mitad del marco a cuyo idioma pertenecen.

**Configuración → Estilo de la ventana emergente** ofrece cuatro aspectos, cada uno en versión clara y oscura:

| Estilo | Aspecto |
|---|---|
| **Puente** (predeterminado) | Dos mosaicos de colores, verde azulado para el origen y violeta para el destino, unidos por una insignia con una flecha |
| **Página de diccionario** | Tonos de papel, entradas con tipografía serif y un marco de doble línea con un divisor fino |
| **Boleto** | Un talón de entrada con una perforación discontinua, muescas, un sello inclinado `EN → HE` y un encabezado negro |
| **Clásico** | El aspecto sencillo de la 1.0: la palabra encima de la traducción, sin mosaicos, etiquetas ni logotipo, y con fichas de palabras neutras |

| Puente | Página de diccionario | Boleto | Clásico |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Más capturas de pantalla:** todos los estilos, vistas y temas están en [`design/snapshots`](../design/snapshots).
  Abra `design\snapshots.html` localmente para ver una galería con selector.
* **Para regenerarlas:** ejecute `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Maqueta original:** `design\popup-mockup.html`.

## Modo oscuro

**Configuración → Tema** ofrece **Sistema** (predeterminado), **Claro** u **Oscuro**.
Con **Sistema**, la aplicación sigue a Windows (*Configuración → Personalización → Colores → Elegir el modo de aplicación predeterminado*)
y cambia al instante cuando usted lo modifica.

* **Ventana emergente:** cada estilo tiene su propia paleta clara y oscura.
* **Ventana de configuración:** usa el tema nativo de Windows 11 (Fluent) de WPF, con una barra de título oscura.
* **Menú de la bandeja:** usa el modo de color del sistema de WinForms.

## Cómo se captura el texto

1. **UI Automation**: lee directamente la selección o la palabra bajo el cursor (Word, Edge, Bloc de notas y la mayoría de las aplicaciones modernas), sin efectos secundarios.
   También lee el texto de enlaces, botones y etiquetas. Los navegadores (Chrome, Edge, Firefox, aplicaciones Electron)
   construyen sus datos de accesibilidad solo la primera vez que se les solicitan, así que, si un navegador aún no tiene
   nada, Milon vuelve a preguntar al cabo de un momento.
2. **Ctrl+C** (atajo de teclado): copia la selección y después restaura su portapapeles. Se omite en los terminales, donde Ctrl+C interrumpiría el programa en ejecución.
3. **OCR** (opcional, activado de forma predeterminada): lee la palabra en la pantalla con el OCR integrado de Windows,
   que se ejecuta en el propio dispositivo, para el texto de imágenes, PDF escaneados y aplicaciones que no exponen su
   texto. La zona de la pantalla alrededor del cursor se captura en el momento en que pulsa el atajo y se conserva solo
   en memoria. El OCR solo se ejecuta cuando los pasos anteriores no encuentran nada y tarda unos 10–50 ms.
   Lee los idiomas cuyo OCR de Windows está instalado (inglés y la mayoría de los idiomas europeos, ruso, chino,
   japonés, coreano…); Windows no tiene OCR para el hebreo, el tailandés ni las escrituras índicas, y el texto que
   Windows no puede leer se ignora en lugar de adivinarse.
4. **Doble clic** (solo con el atajo del ratón, opcional): selecciona la palabra bajo el cursor y luego la copia. Se omite en botones, enlaces (incluido el texto dentro de un enlace), elementos de listas y en el Explorador.

Cuando no se encuentra nada, se escribe en `error.log` una línea que describe lo que había bajo el cursor (nunca su texto), para ayudar a diagnosticar las aplicaciones que Milon no puede leer.

<a name="data-sources"></a>

## Fuentes de datos

* La traducción, el diccionario, los sinónimos y las definiciones proceden del punto de conexión web de Google Translate (gratuito, sin clave).
* Los sinónimos y antónimos adicionales en inglés proceden de [Datamuse](https://www.datamuse.com/api/) (gratuito, sin clave).
* Los sinónimos en otros idiomas se obtienen a partir de palabras que comparten acepciones en inglés con la palabra
  buscada (el modo Tesauro también amplía la búsqueda a través de las dos acepciones principales en inglés).
* Los tipos de cambio proceden de [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, gratuito, sin clave, actualizado a diario).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) es la alternativa de respaldo.
  Los factores de conversión de unidades están integrados y coinciden con los de la Calculadora de Windows.

### Cuando Google Translate limita las solicitudes

El punto de conexión web gratuito de Google no es oficial y limita las direcciones IP con mucho tráfico (en las oficinas suelen compartir una), por lo que su límite no se puede ampliar.
Las [cuotas de Cloud Translation](https://cloud.google.com/translate/quotas) solo se aplican a la API de pago Cloud Translation, basada en clave,
que no ofrece datos de diccionario ni de sinónimos. En su lugar, Milon gestiona el límite así:

* **Caché:** las búsquedas se recuerdan en `%APPDATA%\Milon\cache.json` (hasta 1,500 entradas, 30 días), de modo que las
  palabras repetidas no vuelven a consultar a Google. El modo Tesauro hace como máximo 3 solicitudes por palabra.
* **Pausa de enfriamiento:** cuando Google rechaza una solicitud, Milon deja de consultarlo durante 2 minutos (tiempo que se duplica hasta 30 minutos mientras siga rechazándolas).
* **Fuentes de respaldo**, que se usan automáticamente en este orden:
  1. **Azure Translator**, si añade su propia clave en **Configuración → Fuentes de traducción**.
     El nivel gratuito F0 incluye 2 millones de caracteres al mes. Traduce todos los idiomas; las búsquedas de
     diccionario funcionan entre el inglés y unos 50 idiomas. También puede convertir Azure en la fuente principal.
  2. **[Wiktionary](https://en.wiktionary.org)** a través de [freedictionaryapi.com](https://freedictionaryapi.com) (gratuito, sin clave,
     1,000 solicitudes por hora) para palabras sueltas y frases cortas cuando uno de los lados es el inglés: acepciones en
     inglés de palabras en otros idiomas, y definiciones, sinónimos y traducciones en inglés. Las palabras flexionadas
     (p. ej., `casas`) se buscan por su forma base.
     El contenido de Wiktionary tiene licencia [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); la ventana emergente enlaza a la página de origen.
  3. **[MyMemory](https://mymemory.translated.net)** (gratuito, sin clave) para frases, para pares sin inglés y para las
     palabras que Wiktionary no puede traducir. Permite 5,000 caracteres al día, o 50,000 si introduce una dirección de correo electrónico en la configuración.
* El pie de la ventana emergente muestra qué fuente respondió (p. ej., *Fuentes de traducción: Wiktionary · MyMemory*). Solo se muestra un error si fallan todas las fuentes.

#### Cómo obtener una clave gratuita de Azure Translator

1. En el [portal de Azure](https://portal.azure.com), elija **Create a resource → Translator**.
2. Seleccione el plan de tarifa **Free F0** y una región (o Global).
3. Abra la página **Keys and Endpoint** del recurso y copie **Key 1** y **Location/Region**.
4. Péguelos en **Configuración → Fuentes de traducción** y haga clic en **Probar clave**.

La clave se guarda cifrada para su usuario de Windows (DPAPI), no como texto sin formato.

## Compilar desde el código fuente

Requiere el SDK de .NET 10 en Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** comprueba las tablas de cadenas de la interfaz, publica un `Milon.exe` autocontenido de un
  solo archivo, ejecuta la autoprueba sin conexión y compila el MSI.
  El MSI se compila con [WiX Toolset](https://wixtoolset.org) v5, que `dotnet build` descarga automáticamente.
  Los archivos fuente del instalador están en `installer\`. El icono de la aplicación, `assets\Milon.ico`, lo dibuja
  `IconFactory.cs`; después de cambiar el diseño, vuelva a generarlo con `Milon.exe --export-icon assets\Milon.ico`
  (o elimínelo y vuelva a ejecutar el script).
* **CI:** GitHub Actions compila el MSI en cada push a `main` (consulte `.github/workflows/ci.yml`).
* **Publicación de versiones:** incremente `<Version>` en `Milon.csproj`, actualice `CHANGELOG.md`, `README.md` y los
  README traducidos de `README\`, compile y, después, ejecute `gh release create vX.Y dist\Milon-X.Y-x64.msi`. Los MSI más
  recientes actualizan las instalaciones anteriores en el mismo lugar.
* **Autoprueba:** también representa fuera de pantalla todos los estilos de la ventana emergente, así como la ventana
  emergente y todas las pestañas de la configuración en los 21 idiomas de la interfaz (comprobando que no se corte nada y
  que los selectores de unidades del convertidor queden alineados). `--snapshots <folder>` los guarda como PNG.
* **Cadenas de la interfaz:** el texto visible para el usuario se escribe en inglés dentro de `L.T("…")` / `L.F("…", args)`
  (consulte `Localization.cs`). Después de añadir o modificar cadenas, ejecute `./i18n/Update-Strings.ps1 -Translate`:
  actualiza el catálogo en inglés (`i18n\en.json`) y traduce automáticamente las cadenas nuevas a los otros 20 idiomas
  (marcadas con `"reviewed": false`). Sin `-Translate`, solo informa de lo que falta; `-Check` hace fallar la compilación
  cuando una tabla no está actualizada.

### Archivos

* **Registro de la autoprueba:** `%APPDATA%\Milon\selftest.log` (añada `--offline` para omitir las comprobaciones de red).
* **Configuración y errores:** `%APPDATA%\Milon\settings.json` y `error.log` en la misma carpeta.
* **Caché de búsquedas:** `%APPDATA%\Milon\cache.json`. Se puede eliminar sin problemas.
* **Actualización desde Instant Translator:** la configuración de la antigua carpeta `%APPDATA%\InstantTranslator` se copia en el primer inicio.

## Limitaciones conocidas

* Las aplicaciones que se ejecutan como administrador no se pueden leer a menos que Milon también se ejecute como administrador.
* El texto en escrituras sin OCR de Windows (hebreo, tailandés, escrituras índicas…) no se puede leer dentro de imágenes ni de PDF que solo contienen imágenes.
* El reconocimiento de unidades abarca los símbolos habituales, los códigos de moneda y las grafías de las unidades. Use las listas desplegables para todo lo que no reconozca.
* Los pares sin inglés no tienen entradas de diccionario (Google no las proporciona) y, cuando Google limita las
  solicitudes, solo obtienen una traducción de MyMemory.
* Las traducciones de la interfaz distintas del inglés son automáticas; las correcciones son bienvenidas.

## Hoja de ruta

* Instalador firmado digitalmente

## Licencia

[MIT](../LICENSE). Milon envía el texto que busca a Google Translate y Datamuse (y, cuando es necesario, a Azure Translator,
freedictionaryapi.com y MyMemory), y descarga los tipos de cambio de los servicios indicados en [Fuentes de datos](#data-sources).
Se aplican las condiciones propias de esos servicios. Los datos de diccionario de Wiktionary tienen licencia CC BY-SA 4.0.
