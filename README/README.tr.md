# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · **Türkçe** · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (İbranicede "sözlük" anlamına gelir) küçük bir Windows sistem tepsisi aracıdır. Tek tıklamayla **herhangi iki dil**
arasında çeviri yapar, bir **eş anlamlılar sözlüğü** gösterir ve fiyatları ve ölçüleri Windows Hesap Makinesi gibi
**dönüştürür**. Arayüzü 21 dilde kullanılabilir.

Geçerli sürüm: **2.2.2** (bkz. [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Milon açılır penceresi: 'happy' kelimesinin İbraniceye çevirisi, Köprü stili" width="440">

## Kurulum

En son **Milon-x.y-x64.msi** dosyasını [Sürümler](https://github.com/elSagie/Milon/releases) sayfasından indirip çalıştırın.

* **Yönetici yetkisi veya .NET gerekmez:** geçerli kullanıcı için `%LocalAppData%\Programs\Milon` klasörüne, bir Başlat menüsü kısayoluyla birlikte kurulur.
* **SmartScreen:** yükleyici henüz kod imzalı değildir. Windows SmartScreen uyarı verirse **Ek bilgi → Yine de çalıştır** seçeneğini belirleyin.
* **Kaldırma:** **Ayarlar → Uygulamalar → Yüklü uygulamalar → Milon** yolunu kullanın. Bu işlem *Windows ile başlat* kaydını da kaldırır.

### Gereksinimler

* **Windows:** x64 veya ARM64 bir bilgisayarda Windows 10 sürüm 1809 veya üzeri ya da Windows 11.
* **.NET:** hiçbir şey kurmanız gerekmez. Yükleyiciler ve Microsoft Store sürümü .NET 10 çalışma zamanını içerir. .NET 10 SDK yalnızca kaynak koddan derlemek için gerekir.
* **İnternet bağlantısı:** çeviriler, eş anlamlılar ve döviz kurları için. Dönüştürücü, en son indirilen kurlarla çevrimdışı da çalışır.
* **İsteğe bağlı:** ekrandan metin okuma (OCR) ve yazım önerileri, Windows dil ayarlarında eklenmiş diller için Windows'un yerleşik desteğini kullanır.

## Kullanım

| İşlem | Varsayılan kısayol |
|---|---|
| Seçili metni çevir | **Ctrl+F10** |
| Seçili metin için eş anlamlılar sözlüğü (aynı dilde) | **Ctrl+F11** |
| Fare imlecinin altındaki kelimeyi çevir | **Ctrl+Sağ tık** |
| Fare imlecinin altındaki kelime için eş anlamlılar sözlüğü | **Ctrl+Shift+Sağ tık** |
| Bir sayıyı, fiyatı veya ölçüyü dönüştür | Aynı kısayollar, örneğin `$25`, `100 ₪`, `5 km`, `72°F` üzerinde |
| Elle arama | Tepsi simgesine sol tıklayın, kelimeyi çerçeveye yazın, Enter tuşuna basın |
| Dönüştürücü | Tepsi simgesi → **Dönüştürücü…** veya açılır penceredeki **Dönüştür** sekmesi |

Dört kısayolun tümü **Ayarlar** penceresinde değiştirilebilir (veya devre dışı bırakılabilir) (tepsi simgesi → Ayarlar… ya da açılır penceredeki dişli simgesi).
Ayarlar penceresinde dört sekme vardır: **Diller ve kısayollar**, **Davranış ve dönüştürücü**, **Çeviri kaynakları** ve **Hakkında**
(sürüm, bağlantılar, veri kaynakları ve bir hata raporuna kopyalanabilecek sistem ayrıntıları).

* Çeviri yönü otomatiktir: **Benim dilim** olarak seçilen dildeki metin **Diğer dil** olarak seçilen dile, diğer dildeki
  (ya da herhangi bir üçüncü dildeki) metin ise Benim dilime çevrilir. Bkz. [Diller](#languages).
* **Çeviri modu**; çeviriyi, (Latin dışı yazı sistemleri için) harf çevirisini, sözlük anlamlarını (geri çevirileriyle birlikte),
  kaynak dildeki eş anlamlıları ve taraflardan biri İngilizce olduğunda çevirinin eş anlamlılarını gösterir.
* **Eş anlamlılar modu**; aynı dildeki eş anlamlıları, ayrıca İngilizce için zıt anlamlıları ve mevcut olduğunda tanımları gösterir.
* Bir kelimeyi aramak için açılır penceredeki herhangi bir kelimeye tıklayın. Geri gitmek için **←** düğmesini (veya Alt+Left), açılır pencereyi açık tutmak için raptiyeyi kullanın.
* Kaynak dili düzeltmek veya başka bir dile çevirmek için çerçevenin iki yarısından birindeki **dil adına** tıklayın.
* Alt bilgi, yanıtı veren hizmetin adını gösterir (ör. *Çeviri kaynağı: Google Translate*) ve metni Google Translate'te,
  Morfix'te (İbranice söz konusu olduğunda), Thesaurus.com'da (İngilizce) veya Wiktionary'de açan bağlantılar içerir.

<a name="languages"></a>

## Diller

**Ayarlar → Diller** dil çiftini belirler:

| Ayar | Varsayılan | Anlamı |
|---|---|---|
| **Benim dilim** | Windows görüntüleme diliniz | Aradığınız ve Benim dilimde olmayan her şey bu dile çevrilir |
| **Şu dile çevir** | İngilizce (Benim dilim İngilizceyse istediğiniz dili burada seçin) | Benim dilimdeki metin bu dile çevrilir |
| **Milon'un dili** | Benim dilimle aynı | Menülerin, açılır pencerenin ve ayarların dili |

* **Kapsam:** Google Translate'in desteklediği tüm diller (~130). 21 dil tam olarak desteklenir: İngilizce, Çince,
  Hintçe, İspanyolca, Arapça, Fransızca, Bengalce, Portekizce, Rusça, Endonezce, Urduca, Almanca, Japonca, Marathice, Teluguca,
  Türkçe, Tamilce, Vietnamca, Korece, İtalyanca ve İbranice. Tam destek; bu dillere göre ayarlanmış dil algılama, yazı sistemi
  için bir Windows yazı tipi ve bir arayüz çevirisi anlamına gelir.
* **Algılama yerel olarak ve anında yapılır:** çoğu durumda yazı sistemi (İbrani, Kiril, Devanagari, kana…) belirleyicidir.
  Aynı yazı sistemini paylaşan diller, kendilerine özgü harfleri ve en sık kullanılan kelimeleriyle ayırt edilir (`¿Dónde está?` İspanyolcadır).
  Durum belirsiz olduğunda (`casa` gibi tek bir kelimede) dili Google aynı istekte algılar. Metin yalnızca hedef dilde
  olduğu ortaya çıkarsa bir kez daha, ters yönde gönderilir.
* **Her çiftte neler elde edersiniz:** taraflardan biri İngilizce olduğunda tam sözlük, her iki tarafta eş anlamlılar ve
  tanımlar elde edersiniz. İngilizce içermeyen çiftler (ör. İspanyolca → Japonca) çeviriyi ve kaynak dildeki eş anlamlıları alır.
  Bu eş anlamlılar için Milon paralel olarak İngilizceye fazladan bir istek gönderir; böylece açılır pencere yavaşlamaz, ancak
  Google'ın ücretsiz kotası biraz daha hızlı tükenir. Zıt anlamlılar yalnızca İngilizce için sunulur.
* **Sağdan sola:** İbranice, Arapça, Urduca, Farsça ve sağdan sola yazılan diğer metinler sağdan sola gösterilir. Arayüz
  İbranice, Arapça veya Urduca olduğunda açılır pencerenin ve Ayarlar penceresinin tamamı yansıtılır.
* **Arayüz çevirileri:** kaynak, İngilizce metindir; diğer 20 dil makine çevirisidir (`i18n\<code>.json`) ve incelemeye
  açıktır. Para birimi adları Windows'tan gelir ve İngilizce kalır.
* Bu sayfa, referans sürüm olan [İngilizce README](../README.md) dosyasından çevrilmiştir.

## Dönüştürücü

**Dönüştür** sekmesi, Windows Hesap Makinesi'nin dönüştürücüleri gibi çalışır ve aynı 13 kategoriyi sunar:
Para birimi, Hacim, Uzunluk, Ağırlık ve Kütle, Sıcaklık, Enerji, Alan, Hız, Zaman, Güç, Veri, Basınç ve Açı.

* **Otomatik algılama:** bir sayı üzerinde kısayol kullanıldığında çevirmen yerine dönüştürücü açılır.
  Sayının yanındaki birim veya para birimi; simgesinden, para birimi kodundan veya yaygın adından tanınır: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` ve daha fazlası.
  * **Fiyatlar** yerel para biriminize, yerel para biriminden de USD'ye dönüştürülür.
  * **Ölçüler** metrik/İngiliz ölçü sistemindeki karşılıklarına dönüştürülür (km → mil, °C → °F, kg → lb...).
  * **Yalın bir sayı**, Hesap Makinesi'nde olduğu gibi en son seçtiğiniz kategoriyi ve birimleri kullanır.
* **Panel:** kategoriyi ve kaynak/hedef birimleri seçin, bir miktar yazın, birimlerin yerini değiştirin ve değeri diğer
  tüm birimlerde (veya popüler para birimlerinde) görün. Bir değeri hedef birim yapmak için üzerine tıklayın. Ctrl+C veya kopyala düğmesi sonucu kopyalar.
* **Her iki yönde kurlar:** sonuç `1 USD = 3.3244 ILS` değerini, miktar ise bunun tersini, `1 ILS = 0.3008 USD` değerini gösterir
  (4 ondalık basamağa yuvarlanır).
* **Döviz kurları:** Hesap Makinesi'nde olduğu gibi günde bir kez otomatik olarak güncellenir. Hemen yenilemek için **Kurları güncelle** düğmesine tıklayın.
  Son kurlar `%APPDATA%\Milon\rates.json` dosyasında önbelleğe alınır; böylece para birimi dönüştürme çevrimdışı da çalışır.
* **Ayarlar → Davranış ve dönüştürücü:** yerel para birimini belirler (varsayılan: Windows bölgenizin para birimi) ve otomatik
  sayı algılamayı kapatmanıza olanak tanır.

## Açılır pencere stilleri

Açılır pencere, aranan kelimeyi ve çevirisini ikiye bölünmüş tek bir çerçeve içinde yan yana gösterir.
Dönüştürücüde çerçeve miktarı ve sonucu içerir; ortadaki rozet ise birimlerin yerini değiştirir.
Uzun cümleler alt alta dizilir: kaynak üstte, çeviri altta. Çerçevenin altındaki listelerde yer alan kelimeler,
ait oldukları dilin bulunduğu çerçeve yarısıyla aynı renkte gösterilir.

**Ayarlar → Açılır pencere stili**, her biri açık ve koyu renkte olmak üzere dört görünüm sunar:

| Stil | Görünüm |
|---|---|
| **Köprü** (varsayılan) | Kaynak için camgöbeği, hedef için mor renkte iki kutucuk; bunları bir ok rozeti birleştirir |
| **Sözlük sayfası** | Kâğıt tonları, serif yazı tipinde madde başı kelimeler, ince bir ayırıcısı olan çift çizgili bir çerçeve |
| **Bilet** | Kesik çizgili bir delik hattı, çentikler, eğik bir `EN → HE` damgası ve siyah bir başlık içeren bir bilet koçanı |
| **Klasik** | Sade 1.0 görünümü: kelime çevirinin üstünde; kutucuk, etiket veya logo yok ve nötr kelime çipleri |

| Köprü | Sözlük sayfası | Bilet | Klasik |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Daha fazla ekran görüntüsü:** tüm stiller, görünümler ve temalar [`design/snapshots`](../design/snapshots) klasöründedir.
  Aralarında geçiş yapılabilen bir galeri için `design\snapshots.html` dosyasını yerel olarak açın.
* **Yeniden oluşturma:** `Milon.exe --selftest --offline --snapshots design\snapshots` komutunu çalıştırın.
* **Orijinal maket:** `design\popup-mockup.html`.

## Koyu mod

**Ayarlar → Tema**; **Sistem** (varsayılan), **Açık** veya **Koyu** seçeneklerini sunar.
**Sistem** seçiliyken uygulama Windows ayarını izler (*Ayarlar → Kişiselleştirme → Renkler → Varsayılan uygulama modunuzu seçin*)
ve siz bu ayarı değiştirdiğinizde anında geçiş yapar.

* **Açılır pencere:** her açılır pencere stilinin kendi açık ve koyu renk paleti vardır.
* **Ayarlar penceresi:** WPF'nin yerel Windows 11 (Fluent) temasını koyu bir başlık çubuğuyla kullanır.
* **Tepsi menüsü:** WinForms sistem renk modunu kullanır.

## Metin nasıl yakalanır

1. **UI Automation**: seçimi veya imlecin altındaki kelimeyi doğrudan okur (Word, Edge, Not Defteri, çoğu modern uygulama) ve hiçbir yan etkisi yoktur.
   Bağlantıların, düğmelerin ve etiketlerin metnini de okur. Tarayıcılar (Chrome, Edge, Firefox, Electron uygulamaları)
   erişilebilirlik verilerini yalnızca ilk kez istendiğinde oluşturur; bu nedenle bir tarayıcıda henüz veri yoksa Milon kısa bir süre sonra yeniden sorar.
2. **Ctrl+C** (klavye kısayolu): seçimi kopyalar, ardından panonuzu eski haline getirir. Ctrl+C'nin çalışan programı yarıda keseceği terminallerde bu adım atlanır.
3. **OCR** (isteğe bağlı, varsayılan olarak açık): görüntülerdeki, taranmış PDF'lerdeki ve metnini dışarıya sunmayan
   uygulamalardaki metinler için kelimeyi Windows'un yerleşik, cihaz üzerinde çalışan OCR'ı ile ekrandan okur. İmlecin
   çevresindeki ekran alanı kısayola bastığınız anda yakalanır ve yalnızca bellekte tutulur. OCR yalnızca yukarıdaki adımlar hiçbir şey bulamadığında çalışır ve yaklaşık 10–50 ms sürer.
   Windows OCR'ı yüklü olan dilleri okur (İngilizce ve çoğu Avrupa dili, Rusça, Çince, Japonca, Korece…); Windows'ta
   İbranice, Tayca veya Hint yazı sistemleri için OCR yoktur ve Windows'un okuyamadığı metin tahmin edilmek yerine
   yok sayılır.
4. **Çift tıklama** (yalnızca fare kısayolunda, isteğe bağlı): imlecin altındaki kelimeyi seçer, ardından kopyalar. Bu adım düğmelerde, bağlantılarda (bağlantı içindeki metin dahil), liste öğelerinde ve Dosya Gezgini'nde atlanır.

Hiçbir şey bulunamadığında, Milon'un okuyamadığı uygulamaların teşhisine yardımcı olmak için imlecin altında ne olduğunu açıklayan tek bir satır (asla metnin kendisi değil) `error.log` dosyasına yazılır.

<a name="data-sources"></a>

## Veri kaynakları

* Çeviri, sözlük, eş anlamlılar ve tanımlar Google Translate web uç noktasından gelir (ücretsiz, anahtar gerekmez).
* Ek İngilizce eş anlamlılar ve zıt anlamlılar [Datamuse](https://www.datamuse.com/api/) hizmetinden gelir (ücretsiz, anahtar gerekmez).
* Diğer dillerdeki eş anlamlılar, aranan kelimeyle ortak İngilizce anlamları paylaşan kelimelerden türetilir
  (Eş anlamlılar modu, aramayı en üstteki iki İngilizce anlam üzerinden de genişletir).
* Döviz kurları [ExchangeRate-API](https://www.exchangerate-api.com) hizmetinden gelir (`open.er-api.com`, ücretsiz, anahtar gerekmez, günlük güncellenir).
  Yedek kaynak olarak [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) kullanılır.
  Birim dönüştürme katsayıları yerleşiktir ve Windows Hesap Makinesi'ndekilerle aynıdır.

### Google Translate istekleri sınırladığında

Google'ın ücretsiz web uç noktası resmî değildir ve yoğun IP adreslerini kısıtlar (ofisler çoğu zaman tek bir IP adresini paylaşır); bu nedenle sınırı artırılamaz.
[Cloud Translation kotaları](https://cloud.google.com/translate/quotas) yalnızca ücretli, anahtar tabanlı Cloud Translation API için geçerlidir
ve bu API sözlük veya eş anlamlı verisi sunmaz. Milon bunun yerine sınırı kendisi yönetir:

* **Önbellek:** aramalar `%APPDATA%\Milon\cache.json` dosyasında hatırlanır (en fazla 1.500 kayıt, 30 gün); böylece tekrarlanan kelimeler için
  Google'a yeniden başvurulmaz. Eş anlamlılar modu kelime başına en fazla 3 istek yapar.
* **Bekleme süresi:** Google bir isteği reddettikten sonra Milon 2 dakika boyunca Google'a istek göndermez (Google reddetmeyi sürdürdükçe bu süre ikiye katlanarak 30 dakikaya kadar çıkar).
* **Yedek kaynaklar** otomatik olarak şu sırayla kullanılır:
  1. **Azure Translator**: **Ayarlar → Çeviri kaynakları** bölümüne kendi anahtarınızı eklerseniz.
     Ücretsiz F0 katmanı ayda 2 milyon karakter içerir. Tüm dilleri çevirir; sözlük aramaları İngilizce ile yaklaşık
     50 dil arasında çalışır. Azure'u ana kaynak olarak da ayarlayabilirsiniz.
  2. **[Wiktionary](https://en.wiktionary.org)**: [freedictionaryapi.com](https://freedictionaryapi.com) üzerinden (ücretsiz, anahtar gerekmez,
     saatte 1.000 istek), taraflardan biri İngilizce olduğunda tek kelimeler ve kısa ifadeler için: diğer dillerdeki kelimelerin
     İngilizce anlamları ile İngilizce tanımlar, eş anlamlılar ve çeviriler. Çekimli kelimeler (ör. `casas`) kök biçimleriyle
     aranır.
     Wiktionary içeriği [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) lisanslıdır; açılır pencere kaynak sayfaya bağlantı verir.
  3. **[MyMemory](https://mymemory.translated.net)** (ücretsiz, anahtar gerekmez): cümleler, İngilizce içermeyen çiftler ve
     Wiktionary'nin çeviremediği kelimeler için. Günde 5.000 karaktere, Ayarlar'da bir e-posta adresi girerseniz 50.000 karaktere izin verir.
* Açılır pencerenin alt bilgisi hangi kaynağın yanıt verdiğini gösterir (ör. *Çeviri kaynakları: Wiktionary · MyMemory*). Yalnızca tüm kaynaklar başarısız olursa hata alırsınız.

#### Ücretsiz Azure Translator anahtarı alma

1. [Azure portalında](https://portal.azure.com) **Create a resource → Translator** seçeneğini belirleyin.
2. **Free F0** fiyatlandırma katmanını ve bir bölgeyi (veya Global) seçin.
3. Kaynağın **Keys and Endpoint** sayfasını açın ve **Key 1** ile **Location/Region** değerlerini kopyalayın.
4. Bunları **Ayarlar → Çeviri kaynakları** bölümüne yapıştırın ve **Anahtarı test et** düğmesine tıklayın.

Anahtar düz metin olarak değil, Windows kullanıcınıza özel olarak şifrelenmiş biçimde (DPAPI) saklanır.

## Kaynaktan derleme

Windows 10/11 üzerinde .NET 10 SDK gerektirir.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** arayüz metin tablolarını denetler, bağımsız (self-contained), tek dosyalık bir `Milon.exe` yayımlar,
  çevrimdışı kendi kendine testi çalıştırır ve MSI'yı derler.
  MSI, `dotnet build` komutunun otomatik olarak indirdiği [WiX Toolset](https://wixtoolset.org) v5 ile derlenir.
  Yükleyici kaynakları `installer\` klasöründedir. Uygulama simgesi `assets\Milon.ico`, `IconFactory.cs` tarafından çizilir;
  tasarımı değiştirdikten sonra simgeyi `Milon.exe --export-icon assets\Milon.ico` ile yeniden oluşturun (veya dosyayı silip betiği yeniden çalıştırın).
* **CI:** GitHub Actions, `main` dalına yapılan her push işleminde MSI'yı derler (bkz. `.github/workflows/ci.yml`).
* **Sürüm yayımlama:** `Milon.csproj` içindeki `<Version>` değerini artırın; `CHANGELOG.md`, `README.md` ve `README\` klasöründeki
  çevrilmiş README dosyalarını güncelleyin; derleyin, ardından `gh release create vX.Y dist\Milon-X.Y-x64.msi` komutunu çalıştırın. Daha yeni MSI'lar eski kurulumları yerinde yükseltir.
* **Kendi kendine test:** ayrıca her açılır pencere stilini ekran dışında işler; açılır pencereyi ve her Ayarlar sekmesini de 21 arayüz
  dilinin tamamında işler (hiçbir şeyin kesilmediğini ve dönüştürücünün birim seçicilerinin hizalı olduğunu denetler). `--snapshots <folder>` bunları PNG olarak kaydeder.
* **Arayüz metinleri:** kullanıcının gördüğü metinler `L.T("…")` / `L.F("…", args)` içinde İngilizce olarak yazılır (bkz. `Localization.cs`).
  Metin ekledikten veya değiştirdikten sonra `./i18n/Update-Strings.ps1 -Translate` komutunu çalıştırın: bu komut İngilizce kataloğu
  (`i18n\en.json`) günceller ve yeni metinleri diğer 20 dile makine çevirisiyle çevirir (`"reviewed": false` olarak işaretlenir).
  `-Translate` olmadan yalnızca eksik olanları bildirir; `-Check` ise bir tablo güncel değilse derlemeyi başarısız kılar.

### Dosyalar

* **Kendi kendine test günlüğü:** `%APPDATA%\Milon\selftest.log` (ağ denetimlerini atlamak için `--offline` ekleyin).
* **Ayarlar ve hatalar:** `%APPDATA%\Milon\settings.json` ve aynı klasördeki `error.log`.
* **Arama önbelleği:** `%APPDATA%\Milon\cache.json`. Güvenle silinebilir.
* **Instant Translator'dan yükseltme:** eski `%APPDATA%\InstantTranslator` klasöründeki ayarlar ilk başlatmada kopyalanır.

## Bilinen sınırlamalar

* Yönetici olarak çalışan uygulamalar, Milon da yönetici olarak çalışmadığı sürece okunamaz.
* Windows OCR'ı bulunmayan yazı sistemlerindeki (İbranice, Tayca, Hint yazıları…) metinler, görüntülerin ve yalnızca görüntüden oluşan PDF'lerin içinde okunamaz.
* Birim tanıma; yaygın simgeleri, para birimi kodlarını ve birim yazımlarını kapsar. Tanınmayan her şey için açılır listeleri kullanın.
* İngilizce içermeyen çiftlerde sözlük girdisi yoktur (Google bunları sağlamaz) ve Google istekleri sınırladığında
  yalnızca MyMemory çevirisi alınır.
* İngilizce dışındaki arayüz çevirileri makine çevirisidir; düzeltmelerinizi memnuniyetle karşılarız.

## Yol haritası

* Kod imzalı yükleyici

## Lisans

[MIT](../LICENSE). Milon, aradığınız metni Google Translate'e ve Datamuse'a (gerektiğinde ise Azure Translator'a,
freedictionaryapi.com'a ve MyMemory'ye) gönderir ve döviz kurlarını [Veri kaynakları](#data-sources) bölümünde listelenen hizmetlerden indirir.
Bu hizmetlerin kendi koşulları geçerlidir. Wiktionary'den alınan sözlük verileri CC BY-SA 4.0 lisansı altındadır.
