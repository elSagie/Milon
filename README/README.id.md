# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · **Bahasa Indonesia** · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (bahasa Ibrani untuk "kamus") adalah utilitas kecil di baki sistem Windows. Milon menerjemahkan antara
**dua bahasa apa pun** hanya dengan satu klik, menampilkan **tesaurus**, dan **mengonversi** harga serta ukuran seperti
Kalkulator Windows. Antarmukanya tersedia dalam 21 bahasa.

Versi saat ini: **2.2.2** (lihat [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Popup Milon: 'happy' diterjemahkan ke bahasa Ibrani, gaya Jembatan" width="440">

## Instalasi

Unduh **Milon-x.y-x64.msi** terbaru dari halaman [Releases](https://github.com/elSagie/Milon/releases), lalu jalankan.

* **Tanpa hak admin atau .NET:** Milon dipasang untuk pengguna saat ini di `%LocalAppData%\Programs\Milon`, lengkap dengan pintasan di menu Start.
* **SmartScreen:** penginstal belum ditandatangani secara digital (code-signed). Jika Windows SmartScreen menampilkan peringatan, pilih **Info selengkapnya → Tetap jalankan**.
* **Menghapus instalasi:** buka **Pengaturan → Aplikasi → Aplikasi yang diinstal → Milon**. Cara ini juga menghapus entri *Jalankan saat Windows dimulai*.

### Persyaratan

* **Windows:** Windows 10 versi 1809 atau yang lebih baru, atau Windows 11, di PC x64 atau ARM64.
* **.NET:** tidak ada yang perlu dipasang. Penginstal dan versi Microsoft Store sudah menyertakan runtime .NET 10. .NET 10 SDK hanya diperlukan untuk membangun dari kode sumber.
* **Koneksi internet:** untuk terjemahan, sinonim, dan kurs. Konverter juga berfungsi secara offline dengan kurs terakhir yang diunduh.
* **Opsional:** pembacaan teks dari layar (OCR) dan saran ejaan memakai dukungan bawaan Windows untuk bahasa yang ditambahkan di pengaturan bahasa Windows.

## Penggunaan

| Tindakan | Pintasan default |
|---|---|
| Menerjemahkan teks yang dipilih | **Ctrl+F10** |
| Tesaurus (bahasa yang sama) untuk teks yang dipilih | **Ctrl+F11** |
| Menerjemahkan kata di bawah penunjuk mouse | **Ctrl+Klik kanan** |
| Tesaurus untuk kata di bawah penunjuk mouse | **Ctrl+Shift+Klik kanan** |
| Mengonversi angka, harga, atau ukuran | Pintasan yang sama pada, misalnya, `$25`, `100 ₪`, `5 km`, `72°F` |
| Pencarian manual | Klik kiri ikon baki, ketik kata di dalam bingkai, lalu tekan Enter |
| Konverter | Ikon baki → **Konverter…**, atau tab **Konversi** di popup |

Keempat pintasan dapat diubah (atau dinonaktifkan) di **Pengaturan** (ikon baki → Pengaturan…, atau ikon roda gigi di popup).
Pengaturan memiliki empat tab: **Bahasa & pintasan**, **Perilaku & konverter**, **Sumber terjemahan**, dan **Tentang**
(versi, tautan, sumber data, serta detail sistem untuk disalin ke laporan bug).

* Arah terjemahan ditentukan secara otomatis: teks dalam **Bahasa saya** diterjemahkan ke **Bahasa lain**, sedangkan teks
  dalam Bahasa lain (atau bahasa ketiga mana pun) diterjemahkan ke Bahasa saya. Lihat [Bahasa](#languages).
* **Mode terjemahan** menampilkan terjemahan, transliterasi (untuk aksara non-Latin), arti kamus (beserta terjemahan
  baliknya), sinonim dalam bahasa sumber, dan—jika salah satu sisinya bahasa Inggris—sinonim dari terjemahannya.
* **Mode tesaurus** menampilkan sinonim dalam bahasa yang sama, ditambah antonim untuk bahasa Inggris dan definisi jika tersedia.
* Klik kata apa pun di popup untuk mencarinya. Gunakan **←** (atau Alt+Left) untuk kembali, dan pin untuk menjaga popup tetap terbuka.
* Klik **nama bahasa** di salah satu sisi bingkai untuk mengoreksi bahasa sumber atau menerjemahkan ke bahasa lain.
* Bagian bawah popup menyebutkan layanan yang memberikan jawaban (misalnya *Sumber terjemahan: Google Translate*) dan berisi
  tautan untuk membuka teks di Google Translate, Morfix (jika melibatkan bahasa Ibrani), Thesaurus.com (bahasa Inggris), atau Wiktionary.

<a name="languages"></a>

## Bahasa

**Pengaturan → Bahasa** menentukan pasangan bahasa:

| Pengaturan | Default | Arti |
|---|---|---|
| **Bahasa saya** | Bahasa tampilan Windows Anda | Semua yang Anda cari dan tidak dalam Bahasa saya akan diterjemahkan ke bahasa ini |
| **Terjemahkan ke dalam** | Bahasa Inggris (jika Bahasa saya adalah bahasa Inggris, pilih bahasa yang Anda inginkan di sini) | Teks dalam Bahasa saya diterjemahkan ke bahasa ini |
| **Bahasa Milon** | Sama dengan Bahasa saya | Bahasa menu, popup, dan pengaturan |

* **Cakupan:** semua bahasa yang didukung Google Translate (~130). 21 bahasa mendapat dukungan penuh: Inggris, Tionghoa,
  Hindi, Spanyol, Arab, Prancis, Bengali, Portugis, Rusia, Indonesia, Urdu, Jerman, Jepang, Marathi, Telugu,
  Turki, Tamil, Vietnam, Korea, Italia, dan Ibrani. Dukungan penuh berarti deteksi yang disesuaikan, font Windows untuk
  aksaranya, dan terjemahan antarmuka.
* **Deteksi berlangsung secara lokal dan instan:** aksara (Ibrani, Sirilik, Dewanagari, kana…) menentukan sebagian besar kasus.
  Bahasa yang memakai aksara yang sama dibedakan berdasarkan huruf khasnya dan kata-katanya yang paling umum (`¿Dónde está?`
  adalah bahasa Spanyol). Jika masih belum jelas (satu kata seperti `casa`), Google mendeteksi bahasanya dalam permintaan yang
  sama. Hanya jika teks ternyata sudah dalam bahasa target, teks itu dikirim sekali lagi ke arah sebaliknya.
* **Apa yang Anda dapatkan untuk tiap pasangan:** jika salah satu sisinya bahasa Inggris, Anda mendapatkan kamus lengkap,
  sinonim di kedua sisi, dan definisi. Pasangan tanpa bahasa Inggris (misalnya Spanyol → Jepang) mendapatkan terjemahan dan
  sinonim dalam bahasa sumber. Untuk sinonim tersebut, Milon membuat satu permintaan tambahan ke bahasa Inggris secara paralel,
  sehingga popup tidak menjadi lebih lambat, tetapi kuota gratis Google terpakai sedikit lebih cepat. Antonim hanya tersedia
  untuk bahasa Inggris.
* **Kanan ke kiri:** teks Ibrani, Arab, Urdu, Persia, dan teks kanan-ke-kiri lainnya ditampilkan dari kanan ke kiri. Dengan
  antarmuka berbahasa Ibrani, Arab, atau Urdu, seluruh popup dan jendela Pengaturan ditampilkan secara tercermin.
* **Terjemahan antarmuka:** teks bahasa Inggris adalah sumbernya; 20 bahasa lainnya merupakan terjemahan mesin
  (`i18n\<code>.json`) dan terbuka untuk ditinjau. Nama mata uang berasal dari Windows dan tetap dalam bahasa Inggris.
* Halaman ini diterjemahkan dari [README bahasa Inggris](../README.md), yang merupakan versi acuan.

## Konverter

Tab **Konversi** bekerja seperti konverter di Kalkulator Windows, dengan 13 kategori yang sama:
Mata uang, Volume, Panjang, Berat dan Massa, Suhu, Energi, Luas, Kecepatan, Waktu, Daya, Data, Tekanan, dan Sudut.

* **Deteksi otomatis:** menggunakan pintasan pada sebuah angka akan membuka konverter, bukan penerjemah.
  Satuan atau mata uang di samping angka dikenali dari simbol, kode mata uang, atau nama umumnya: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph`, dan lainnya.
  * **Harga** dikonversi ke mata uang lokal Anda, dan dari mata uang lokal ke USD.
  * **Ukuran** dikonversi ke padanan metrik/imperialnya (km → mil, °C → °F, kg → lb...).
  * **Angka tanpa satuan** menggunakan kategori dan satuan terakhir yang Anda pilih, seperti pada Kalkulator.
* **Panel:** pilih kategori serta satuan asal/tujuan, ketik jumlahnya, tukar satuan, dan lihat nilainya dalam semua satuan lain
  (atau mata uang populer). Klik sebuah nilai untuk menjadikannya satuan tujuan. Ctrl+C atau tombol salin akan menyalin hasilnya.
* **Kurs dua arah:** hasil menampilkan `1 USD = 3.3244 ILS`, sedangkan jumlah menampilkan kebalikannya, `1 ILS = 0.3008 USD`
  (dibulatkan hingga 4 desimal).
* **Nilai tukar:** seperti di Kalkulator, nilai tukar diperbarui otomatis sekali sehari. Klik **Perbarui kurs** untuk memperbaruinya sekarang.
  Nilai tukar terakhir disimpan dalam cache di `%APPDATA%\Milon\rates.json`, sehingga konversi mata uang juga berfungsi secara offline.
* **Pengaturan → Perilaku & konverter:** menentukan mata uang lokal (default: mata uang wilayah Windows Anda) dan dapat menonaktifkan
  deteksi angka otomatis.

## Gaya popup

Popup menampilkan kata yang dicari dan terjemahannya berdampingan dalam satu bingkai yang terbagi dua.
Di konverter, bingkai berisi jumlah dan hasilnya, dan lencana di tengahnya menukar satuan.
Kalimat panjang ditampilkan bertumpuk: sumber di atas, terjemahan di bawah. Kata-kata dalam daftar di bawah bingkai diberi warna
yang sama dengan sisi bingkai yang memuat bahasanya.

**Pengaturan → Gaya munculan** menawarkan empat tampilan, masing-masing dalam versi terang dan gelap:

| Gaya | Tampilan |
|---|---|
| **Jembatan** (default) | Dua ubin berwarna, hijau toska untuk sumber dan ungu untuk target, dihubungkan oleh lencana panah |
| **Halaman kamus** | Nuansa kertas, kata kepala berhuruf serif, bingkai bergaris ganda dengan pembatas tipis |
| **Tiket** | Sobekan tiket dengan perforasi putus-putus, takik, stempel `EN → HE` yang miring, dan header hitam |
| **Klasik** | Tampilan polos versi 1.0: kata di atas terjemahan, tanpa ubin, label, atau logo, dengan chip kata berwarna netral |

| Jembatan | Halaman kamus | Tiket | Klasik |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Tangkapan layar lainnya:** setiap gaya, tampilan, dan tema ada di [`design/snapshots`](../design/snapshots).
  Buka `design\snapshots.html` secara lokal untuk melihat galeri yang dapat dialihkan.
* **Membuat ulang tangkapan layar:** jalankan `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Mockup asli:** `design\popup-mockup.html`.

## Mode gelap

**Pengaturan → Tema** menawarkan **Sistem** (default), **Terang**, atau **Gelap**.
Dengan **Sistem**, aplikasi mengikuti Windows (*Pengaturan → Personalisasi → Warna → Pilih mode aplikasi default Anda*)
dan langsung beralih saat Anda mengubahnya.

* **Popup:** setiap gaya popup memiliki palet terang dan gelapnya sendiri.
* **Jendela Pengaturan:** menggunakan tema Windows 11 (Fluent) bawaan WPF dengan bilah judul gelap.
* **Menu baki:** menggunakan mode warna sistem WinForms.

## Cara teks diambil

1. **UI Automation**: membaca pilihan atau kata di bawah kursor secara langsung (Word, Edge, Notepad, sebagian besar aplikasi modern), tanpa efek samping.
   Cara ini juga membaca teks tautan, tombol, dan label. Browser (Chrome, Edge, Firefox, aplikasi Electron) baru membangun
   data aksesibilitasnya saat pertama kali diminta, jadi jika sebuah browser belum memiliki apa pun, Milon bertanya lagi sesaat kemudian.
2. **Ctrl+C** (pintasan keyboard): menyalin pilihan, lalu memulihkan clipboard Anda. Langkah ini dilewati di terminal, karena di sana Ctrl+C akan menghentikan program yang sedang berjalan.
3. **OCR** (opsional, aktif secara default): membaca kata dari layar dengan OCR bawaan Windows yang berjalan di perangkat, untuk teks
   dalam gambar, PDF hasil pindaian, dan aplikasi yang tidak mengekspos teksnya. Layar di sekitar kursor ditangkap tepat saat
   Anda menekan pintasan dan hanya disimpan di memori. OCR hanya berjalan jika langkah-langkah di atas tidak menemukan apa pun, dan memerlukan sekitar 10–50 ms.
   OCR membaca bahasa-bahasa yang OCR Windows-nya terpasang (bahasa Inggris dan sebagian besar bahasa Eropa, Rusia, Tionghoa,
   Jepang, Korea…); Windows tidak memiliki OCR untuk aksara Ibrani, Thai, atau aksara India, dan teks yang tidak dapat dibaca
   Windows diabaikan alih-alih ditebak.
4. **Klik ganda** (hanya untuk pintasan mouse, opsional): memilih kata di bawah kursor, lalu menyalinnya. Langkah ini dilewati pada tombol, tautan (termasuk teks di dalam tautan), item daftar, dan di Explorer.

Jika tidak ada yang ditemukan, satu baris yang menjelaskan apa yang ada di bawah kursor (tidak pernah teksnya) ditulis ke `error.log`, untuk membantu mendiagnosis aplikasi yang tidak dapat dibaca Milon.

<a name="data-sources"></a>

## Sumber data

* Terjemahan, kamus, sinonim, dan definisi berasal dari endpoint web Google Translate (gratis, tanpa kunci).
* Sinonim dan antonim bahasa Inggris tambahan berasal dari [Datamuse](https://www.datamuse.com/api/) (gratis, tanpa kunci).
* Sinonim dalam bahasa lain diturunkan dari kata-kata yang memiliki arti bahasa Inggris yang sama dengan kata yang dicari
  (Mode tesaurus juga memperluasnya melalui dua arti bahasa Inggris teratas).
* Nilai tukar berasal dari [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, gratis, tanpa kunci, diperbarui setiap hari).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) menjadi cadangannya.
  Faktor konversi satuan sudah tertanam di aplikasi dan sama dengan yang ada di Kalkulator Windows.

### Saat Google Translate membatasi permintaan

Endpoint web gratis Google bersifat tidak resmi dan membatasi alamat IP yang sibuk (kantor sering kali berbagi satu alamat IP), sehingga batasnya tidak dapat dinaikkan.
[Kuota Cloud Translation](https://cloud.google.com/translate/quotas) hanya berlaku untuk Cloud Translation API berbayar yang berbasis kunci,
yang tidak memiliki data kamus maupun sinonim. Sebagai gantinya, Milon menangani batas tersebut sendiri:

* **Cache:** hasil pencarian diingat di `%APPDATA%\Milon\cache.json` (hingga 1.500 entri, selama 30 hari), sehingga kata yang berulang
  tidak memanggil Google lagi. Mode tesaurus membuat paling banyak 3 permintaan per kata.
* **Jeda pendinginan:** setelah Google menolak, Milon berhenti menghubunginya selama 2 menit (berlipat dua hingga 30 menit selama Google terus menolak).
* **Sumber cadangan**, yang digunakan secara otomatis dengan urutan berikut:
  1. **Azure Translator**, jika Anda menambahkan kunci Anda sendiri di **Pengaturan → Sumber terjemahan**.
     Tingkat gratis F0 mencakup 2 juta karakter per bulan. Azure menerjemahkan semua bahasa; pencarian kamus berfungsi
     antara bahasa Inggris dan sekitar 50 bahasa. Anda juga dapat menjadikan Azure sebagai sumber utama.
  2. **[Wiktionary](https://en.wiktionary.org)** melalui [freedictionaryapi.com](https://freedictionaryapi.com) (gratis, tanpa kunci,
     1.000 permintaan per jam) untuk kata tunggal dan frasa pendek jika salah satu sisinya bahasa Inggris: arti bahasa Inggris dari
     kata-kata dalam bahasa lain, serta definisi, sinonim, dan terjemahan bahasa Inggris. Kata berinfleksi (misalnya `casas`) dicari
     berdasarkan bentuk dasarnya.
     Konten Wiktionary berlisensi [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); popup menautkan ke halaman sumbernya.
  3. **[MyMemory](https://mymemory.translated.net)** (gratis, tanpa kunci) untuk kalimat, untuk pasangan tanpa bahasa Inggris, dan untuk
     kata yang tidak dapat diterjemahkan Wiktionary. Layanan ini mengizinkan 5.000 karakter per hari, atau 50.000 jika Anda memasukkan alamat email di Pengaturan.
* Bagian bawah popup menunjukkan sumber mana yang menjawab (misalnya *Sumber terjemahan: Wiktionary · MyMemory*). Anda hanya akan melihat pesan galat jika semua sumber gagal.

#### Mendapatkan kunci Azure Translator gratis

1. Di [portal Azure](https://portal.azure.com), pilih **Create a resource → Translator**.
2. Pilih tingkat harga **Free F0** dan sebuah wilayah (atau Global).
3. Buka halaman **Keys and Endpoint** milik sumber daya tersebut, lalu salin **Key 1** dan **Location/Region**.
4. Tempelkan keduanya ke **Pengaturan → Sumber terjemahan** dan klik **Uji kunci**.

Kunci disimpan dalam bentuk terenkripsi untuk pengguna Windows Anda (DPAPI), bukan sebagai teks biasa.

## Membangun dari kode sumber

Memerlukan .NET 10 SDK di Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** memeriksa tabel string antarmuka, menerbitkan `Milon.exe` berupa satu file mandiri (self-contained), menjalankan
  uji mandiri offline, dan membangun MSI.
  MSI dibangun dengan [WiX Toolset](https://wixtoolset.org) v5, yang diunduh secara otomatis oleh `dotnet build`.
  Sumber penginstal ada di `installer\`. Ikon aplikasi `assets\Milon.ico` digambar oleh `IconFactory.cs`; setelah mengubah
  desainnya, buat ulang ikon tersebut dengan `Milon.exe --export-icon assets\Milon.ico` (atau hapus ikonnya dan jalankan skrip lagi).
* **CI:** GitHub Actions membangun MSI pada setiap push ke `main` (lihat `.github/workflows/ci.yml`).
* **Merilis:** naikkan `<Version>` di `Milon.csproj`, perbarui `CHANGELOG.md`, `README.md`, dan README terjemahan di
  `README\`, lakukan build, lalu jalankan `gh release create vX.Y dist\Milon-X.Y-x64.msi`. MSI yang lebih baru akan meningkatkan instalasi lama secara langsung.
* **Uji mandiri:** juga merender setiap gaya popup di luar layar, serta popup dan setiap tab Pengaturan dalam ke-21 bahasa antarmuka
  (memeriksa bahwa tidak ada yang terpotong dan bahwa pemilih satuan di konverter sejajar). `--snapshots <folder>` menyimpannya sebagai PNG.
* **String antarmuka:** teks yang terlihat oleh pengguna ditulis dalam bahasa Inggris di dalam `L.T("…")` / `L.F("…", args)` (lihat `Localization.cs`).
  Setelah menambahkan atau mengubah string, jalankan `./i18n/Update-Strings.ps1 -Translate`: skrip ini memperbarui katalog bahasa Inggris
  (`i18n\en.json`) dan menerjemahkan string baru secara mesin ke 20 bahasa lainnya (ditandai `"reviewed": false`).
  Tanpa `-Translate`, skrip ini hanya melaporkan apa yang belum ada; `-Check` menggagalkan build jika ada tabel yang sudah usang.

### File

* **Log uji mandiri:** `%APPDATA%\Milon\selftest.log` (tambahkan `--offline` untuk melewati pemeriksaan jaringan).
* **Pengaturan dan galat:** `%APPDATA%\Milon\settings.json` dan `error.log` di folder yang sama.
* **Cache pencarian:** `%APPDATA%\Milon\cache.json`. File ini aman untuk dihapus.
* **Meningkatkan dari Instant Translator:** pengaturan dari folder lama `%APPDATA%\InstantTranslator` disalin saat pertama kali dijalankan.

## Keterbatasan yang diketahui

* Aplikasi yang berjalan sebagai administrator tidak dapat dibaca kecuali Milon juga dijalankan sebagai administrator.
* Teks dalam aksara yang tidak memiliki OCR Windows (Ibrani, Thai, aksara India…) tidak dapat dibaca di dalam gambar dan PDF yang hanya berisi gambar.
* Pengenalan satuan mencakup simbol umum, kode mata uang, dan ejaan satuan. Gunakan daftar tarik-turun untuk apa pun yang tidak dikenalinya.
* Pasangan tanpa bahasa Inggris tidak memiliki entri kamus (Google tidak menyediakannya) dan, saat Google membatasi permintaan,
  hanya mendapatkan terjemahan dari MyMemory.
* Terjemahan antarmuka selain bahasa Inggris dibuat oleh mesin; koreksi sangat kami harapkan.

## Rencana pengembangan

* Penginstal yang ditandatangani secara digital (code-signed)

## Lisensi

[MIT](../LICENSE). Milon mengirimkan teks yang Anda cari ke Google Translate dan Datamuse (dan, bila diperlukan, ke Azure Translator,
freedictionaryapi.com, dan MyMemory), serta mengunduh nilai tukar dari layanan yang tercantum di bagian [Sumber data](#data-sources).
Ketentuan masing-masing layanan tersebut berlaku. Data kamus dari Wiktionary dilisensikan di bawah CC BY-SA 4.0.
