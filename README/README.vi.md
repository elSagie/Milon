# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · **Tiếng Việt** · [简体中文](README.zh-CN.md)

**Milon** (trong tiếng Hebrew nghĩa là "từ điển") là một tiện ích nhỏ chạy ở khay hệ thống của Windows. Chỉ với một cú
nhấp chuột, ứng dụng dịch giữa **hai ngôn ngữ bất kỳ**, hiển thị **từ điển đồng nghĩa** và **chuyển đổi** giá tiền cũng như
đơn vị đo giống như Máy tính Windows. Giao diện có sẵn bằng 21 ngôn ngữ.

Phiên bản hiện tại: **2.2.2** (xem [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Cửa sổ bật lên của Milon: 'happy' được dịch sang tiếng Hebrew, kiểu Cầu" width="440">

## Cài đặt

Tải tệp **Milon-x.y-x64.msi** mới nhất từ trang [Releases](https://github.com/elSagie/Milon/releases) rồi chạy tệp đó.

* **Không cần quyền quản trị hay .NET:** ứng dụng được cài cho người dùng hiện tại vào `%LocalAppData%\Programs\Milon`, kèm một lối tắt trong menu Start.
* **SmartScreen:** trình cài đặt hiện chưa được ký mã. Nếu Windows SmartScreen đưa ra cảnh báo, hãy chọn **More info → Run anyway**.
* **Gỡ cài đặt:** vào **Cài đặt → Ứng dụng → Ứng dụng đã cài đặt → Milon**. Thao tác này cũng xóa mục *Khởi động cùng Windows*.

### Yêu cầu hệ thống

* **Windows:** Windows 10 phiên bản 1809 trở lên, hoặc Windows 11, trên máy tính x64 hoặc ARM64.
* **.NET:** không cần cài gì thêm. Các trình cài đặt và phiên bản Microsoft Store đã kèm runtime .NET 10. Chỉ khi biên dịch từ mã nguồn mới cần .NET 10 SDK.
* **Kết nối Internet:** để dịch, tra từ đồng nghĩa và cập nhật tỷ giá. Bộ chuyển đổi vẫn hoạt động ngoại tuyến với tỷ giá tải về gần nhất.
* **Tùy chọn:** tính năng đọc văn bản trên màn hình (OCR) và gợi ý chính tả dùng khả năng tích hợp sẵn của Windows cho các ngôn ngữ đã thêm trong phần cài đặt ngôn ngữ của Windows.

## Cách sử dụng

| Thao tác | Phím tắt mặc định |
|---|---|
| Dịch văn bản đang chọn | **Ctrl+F10** |
| Từ điển đồng nghĩa (cùng ngôn ngữ) cho văn bản đang chọn | **Ctrl+F11** |
| Dịch từ nằm dưới con trỏ chuột | **Ctrl+nhấp chuột phải** |
| Từ điển đồng nghĩa cho từ nằm dưới con trỏ chuột | **Ctrl+Shift+nhấp chuột phải** |
| Chuyển đổi một con số, giá tiền hoặc số đo | Cùng các phím tắt trên, áp dụng cho ví dụ `$25`, `100 ₪`, `5 km`, `72°F` |
| Tra cứu thủ công | Nhấp chuột trái vào biểu tượng ở khay hệ thống, gõ từ vào khung rồi nhấn Enter |
| Bộ chuyển đổi | Biểu tượng ở khay → **Bộ chuyển đổi…**, hoặc tab **Chuyển đổi** trong cửa sổ bật lên |

Cả bốn phím tắt đều có thể thay đổi (hoặc tắt) trong **Cài đặt** (biểu tượng ở khay → Cài đặt…, hoặc biểu tượng bánh răng trong cửa sổ bật lên).
Cửa sổ Cài đặt có bốn tab: **Ngôn ngữ & phím tắt**, **Hành vi & bộ chuyển đổi**, **Nguồn dịch** và **Giới thiệu**
(phiên bản, liên kết, nguồn dữ liệu và thông tin hệ thống để sao chép vào báo cáo lỗi).

* Chiều dịch được xác định tự động: văn bản bằng **Ngôn ngữ của tôi** được dịch sang **Ngôn ngữ khác**, còn văn bản bằng Ngôn ngữ
  khác (hoặc bất kỳ ngôn ngữ thứ ba nào) được dịch sang Ngôn ngữ của tôi. Xem [Ngôn ngữ](#languages).
* **Chế độ dịch** hiển thị bản dịch, phiên âm (đối với các hệ chữ không phải Latinh), nghĩa trong từ điển (kèm bản dịch
  ngược), từ đồng nghĩa trong ngôn ngữ nguồn và, khi một trong hai bên là tiếng Anh, cả từ đồng nghĩa của bản dịch.
* **Chế độ Từ điển đồng nghĩa** hiển thị các từ đồng nghĩa trong cùng một ngôn ngữ, cùng với từ trái nghĩa đối với tiếng Anh và định nghĩa khi có.
* Nhấp vào bất kỳ từ nào trong cửa sổ bật lên để tra cứu từ đó. Dùng **←** (hoặc Alt+Left) để quay lại và biểu tượng ghim để giữ cửa sổ bật lên luôn mở.
* Nhấp vào **tên ngôn ngữ** ở một trong hai nửa của khung để sửa ngôn ngữ nguồn hoặc dịch sang một ngôn ngữ khác.
* Phần chân trang cho biết dịch vụ đã trả kết quả (ví dụ *Nguồn dịch: Google Translate*) và có các liên kết để mở văn bản
  trong Google Translate, Morfix (khi có liên quan đến tiếng Hebrew), Thesaurus.com (tiếng Anh) hoặc Wiktionary.

<a name="languages"></a>

## Ngôn ngữ

**Cài đặt → Ngôn ngữ** dùng để thiết lập cặp ngôn ngữ:

| Thiết lập | Mặc định | Ý nghĩa |
|---|---|---|
| **Ngôn ngữ của tôi** | Ngôn ngữ hiển thị của Windows | Mọi nội dung bạn tra cứu mà không thuộc Ngôn ngữ của tôi đều được dịch sang ngôn ngữ này |
| **Dịch sang** | Tiếng Anh (khi Ngôn ngữ của tôi là tiếng Anh, hãy chọn ngôn ngữ bạn muốn tại đây) | Văn bản bằng Ngôn ngữ của tôi được dịch sang ngôn ngữ này |
| **Ngôn ngữ của Milon** | Giống như ngôn ngữ của tôi | Ngôn ngữ của menu, cửa sổ bật lên và phần cài đặt |

* **Phạm vi hỗ trợ:** mọi ngôn ngữ mà Google Translate hỗ trợ (~130). 21 ngôn ngữ được hỗ trợ đầy đủ: tiếng Anh, tiếng Trung,
  tiếng Hindi, tiếng Tây Ban Nha, tiếng Ả Rập, tiếng Pháp, tiếng Bengal, tiếng Bồ Đào Nha, tiếng Nga, tiếng Indonesia, tiếng Urdu,
  tiếng Đức, tiếng Nhật, tiếng Marathi, tiếng Telugu, tiếng Thổ Nhĩ Kỳ, tiếng Tamil, tiếng Việt, tiếng Hàn, tiếng Ý và tiếng Hebrew.
  Hỗ trợ đầy đủ nghĩa là có khả năng nhận diện được tinh chỉnh, có phông chữ Windows cho hệ chữ đó và có bản dịch giao diện.
* **Nhận diện diễn ra cục bộ và tức thì:** trong hầu hết trường hợp, hệ chữ (Hebrew, Kirin, Devanagari, kana…) là yếu tố quyết định.
  Các ngôn ngữ dùng chung một hệ chữ được phân biệt nhờ những chữ cái đặc trưng và các từ thông dụng nhất (`¿Dónde está?` là tiếng
  Tây Ban Nha). Khi chưa rõ ràng (một từ đơn lẻ như `casa`), Google sẽ nhận diện ngôn ngữ ngay trong cùng một yêu cầu. Chỉ khi văn
  bản hóa ra lại thuộc ngôn ngữ đích thì nó mới được gửi thêm một lần nữa, theo chiều ngược lại.
* **Bạn nhận được gì với từng cặp ngôn ngữ:** khi một bên là tiếng Anh, bạn có đầy đủ từ điển, từ đồng nghĩa ở cả hai bên và
  định nghĩa. Các cặp không có tiếng Anh (ví dụ tiếng Tây Ban Nha → tiếng Nhật) có bản dịch và từ đồng nghĩa trong ngôn ngữ nguồn.
  Để lấy các từ đồng nghĩa đó, Milon gửi thêm một yêu cầu dịch sang tiếng Anh, chạy song song nên cửa sổ bật lên không bị chậm
  đi, nhưng hạn mức miễn phí của Google sẽ bị dùng hết nhanh hơn một chút. Từ trái nghĩa chỉ có cho tiếng Anh.
* **Chữ viết từ phải sang trái:** văn bản tiếng Hebrew, tiếng Ả Rập, tiếng Urdu, tiếng Ba Tư và các ngôn ngữ viết từ phải sang trái
  khác được hiển thị từ phải sang trái. Khi giao diện là tiếng Hebrew, tiếng Ả Rập hoặc tiếng Urdu, toàn bộ cửa sổ bật lên và cửa
  sổ Cài đặt đều được lật đối xứng.
* **Bản dịch giao diện:** văn bản tiếng Anh là bản gốc; 20 ngôn ngữ còn lại là bản dịch máy (`i18n\<code>.json`) và luôn
  sẵn sàng để được rà soát. Tên tiền tệ lấy từ Windows và được giữ nguyên bằng tiếng Anh.
* Trang này được dịch từ [README tiếng Anh](../README.md), vốn là phiên bản tham chiếu.

## Bộ chuyển đổi

Tab **Chuyển đổi** hoạt động giống các bộ chuyển đổi của Máy tính Windows, với cùng 13 nhóm:
Tiền tệ, Thể tích, Chiều dài, Trọng lượng và khối lượng, Nhiệt độ, Năng lượng, Diện tích, Tốc độ, Thời gian, Công suất, Dữ liệu, Áp suất và Góc.

* **Nhận diện tự động:** khi dùng phím tắt trên một con số, bộ chuyển đổi sẽ mở ra thay cho trình dịch.
  Đơn vị hoặc tiền tệ đứng cạnh con số được nhận diện qua ký hiệu, mã tiền tệ hoặc tên thông dụng: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` và nhiều đơn vị khác.
  * **Giá tiền** được quy đổi sang đồng tiền trong nước của bạn, còn giá bằng đồng tiền trong nước được quy đổi sang USD.
  * **Số đo** được chuyển đổi sang đơn vị tương ứng trong hệ mét/hệ đo lường Anh (km → dặm, °C → °F, kg → lb...).
  * **Một con số đứng riêng** sẽ dùng nhóm và các đơn vị bạn chọn lần gần nhất, giống như Máy tính.
* **Bảng điều khiển:** chọn nhóm và đơn vị nguồn/đích, nhập một số lượng, hoán đổi đơn vị và xem giá trị ở tất cả các đơn vị khác
  (hoặc ở các loại tiền tệ phổ biến). Nhấp vào một giá trị để đặt nó làm đơn vị đích. Ctrl+C hoặc nút sao chép sẽ sao chép kết quả.
* **Tỷ giá theo cả hai chiều:** kết quả hiển thị `1 USD = 3.3244 ILS` còn số lượng hiển thị chiều ngược lại, `1 ILS = 0.3008 USD`
  (làm tròn đến 4 chữ số thập phân).
* **Tỷ giá hối đoái:** giống như Máy tính, tỷ giá tự động cập nhật mỗi ngày một lần. Nhấp **Cập nhật tỷ giá** để làm mới ngay.
  Tỷ giá gần nhất được lưu đệm trong `%APPDATA%\Milon\rates.json`, nhờ vậy việc quy đổi tiền tệ vẫn hoạt động khi không có mạng.
* **Cài đặt → Hành vi & bộ chuyển đổi:** thiết lập đồng tiền trong nước (mặc định: đồng tiền của khu vực Windows của bạn) và cho phép
  tắt tính năng tự động nhận diện con số.

## Kiểu cửa sổ bật lên

Cửa sổ bật lên hiển thị từ được tra cứu và bản dịch của nó cạnh nhau trong một khung được chia đôi.
Trong bộ chuyển đổi, khung chứa số lượng và kết quả, còn huy hiệu ở giữa dùng để hoán đổi đơn vị.
Các câu dài được xếp chồng lên nhau: văn bản nguồn ở trên, bản dịch ở dưới. Các từ trong những danh sách bên dưới khung được tô màu
giống nửa khung tương ứng với ngôn ngữ của chúng.

**Cài đặt → Phong cách bật lên** có bốn giao diện, mỗi giao diện đều có bản sáng và bản tối:

| Kiểu | Giao diện |
|---|---|
| **Cầu** (mặc định) | Hai ô màu, xanh mòng két cho văn bản nguồn và tím cho văn bản đích, nối với nhau bằng một huy hiệu mũi tên |
| **Trang từ điển** | Tông màu giấy, từ đầu mục dùng phông chữ có chân, khung viền đôi với một đường phân cách mảnh |
| **Vé** | Một cuống vé có đường răng cưa nét đứt, các vết khía, con dấu `EN → HE` đặt nghiêng và phần đầu màu đen |
| **Cổ điển** | Giao diện đơn giản của bản 1.0: từ nằm trên bản dịch, không có ô màu, nhãn hay logo, và các thẻ từ có màu trung tính |

| Cầu | Trang từ điển | Vé | Cổ điển |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Thêm ảnh chụp màn hình:** mọi kiểu, chế độ xem và chủ đề đều có trong [`design/snapshots`](../design/snapshots).
  Mở `design\snapshots.html` trên máy để xem thư viện ảnh có thể chuyển đổi qua lại.
* **Tạo lại ảnh:** chạy `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Bản phác thảo ban đầu:** `design\popup-mockup.html`.

## Chế độ tối

**Cài đặt → chủ đề** cung cấp các lựa chọn **Hệ thống** (mặc định), **Sáng** hoặc **Tối**.
Với **Hệ thống**, ứng dụng làm theo thiết lập của Windows (*Settings → Personalization → Colors → Choose your default app mode*)
và chuyển đổi ngay lập tức khi bạn thay đổi thiết lập đó.

* **Cửa sổ bật lên:** mỗi kiểu cửa sổ bật lên có bảng màu sáng và tối riêng.
* **Cửa sổ Cài đặt:** dùng chủ đề Windows 11 (Fluent) gốc của WPF với thanh tiêu đề tối.
* **Menu khay hệ thống:** dùng chế độ màu hệ thống của WinForms.

## Cách văn bản được lấy

1. **UI Automation**: đọc trực tiếp vùng chọn hoặc từ nằm dưới con trỏ (Word, Edge, Notepad, hầu hết các ứng dụng hiện đại), không gây tác dụng phụ.
   Phương pháp này cũng đọc được văn bản của liên kết, nút bấm và nhãn. Các trình duyệt (Chrome, Edge, Firefox, ứng dụng Electron) chỉ
   tạo dữ liệu trợ năng khi được yêu cầu lần đầu, vì vậy nếu trình duyệt chưa có dữ liệu, Milon sẽ hỏi lại sau giây lát.
2. **Ctrl+C** (phím tắt bàn phím): sao chép vùng chọn, sau đó khôi phục lại khay nhớ tạm của bạn. Bước này bị bỏ qua trong cửa sổ dòng lệnh, nơi Ctrl+C sẽ ngắt chương trình đang chạy.
3. **OCR** (tùy chọn, bật theo mặc định): đọc từ trên màn hình bằng OCR tích hợp sẵn của Windows, chạy ngay trên thiết bị, dành cho văn bản
   trong hình ảnh, tệp PDF được quét và các ứng dụng không cung cấp văn bản của chúng. Vùng màn hình quanh con trỏ được chụp ngay lúc
   bạn nhấn phím tắt và chỉ được giữ trong bộ nhớ. OCR chỉ chạy khi các bước trên không tìm thấy gì và mất khoảng 10–50 ms.
   OCR đọc được những ngôn ngữ đã cài OCR của Windows (tiếng Anh và hầu hết các ngôn ngữ châu Âu, tiếng Nga, tiếng Trung,
   tiếng Nhật, tiếng Hàn…); Windows không có OCR cho tiếng Hebrew, tiếng Thái hay các hệ chữ Ấn Độ, và văn bản mà Windows không đọc được
   sẽ bị bỏ qua thay vì bị đoán.
4. **Nhấp đúp** (chỉ với phím tắt chuột, tùy chọn): chọn từ nằm dưới con trỏ rồi sao chép từ đó. Bước này bị bỏ qua trên nút bấm, liên kết (kể cả văn bản bên trong liên kết), mục danh sách và trong Explorer.

Khi không tìm thấy gì, một dòng mô tả thứ nằm dưới con trỏ (không bao giờ ghi nội dung văn bản) sẽ được ghi vào `error.log`, nhằm giúp chẩn đoán những ứng dụng mà Milon không đọc được.

<a name="data-sources"></a>

## Nguồn dữ liệu

* Bản dịch, từ điển, từ đồng nghĩa và định nghĩa được lấy từ điểm cuối web của Google Translate (miễn phí, không cần khóa).
* Từ đồng nghĩa và trái nghĩa tiếng Anh bổ sung được lấy từ [Datamuse](https://www.datamuse.com/api/) (miễn phí, không cần khóa).
* Từ đồng nghĩa trong các ngôn ngữ khác được suy ra từ những từ có chung nghĩa tiếng Anh với từ được tra cứu
  (Chế độ Từ điển đồng nghĩa còn mở rộng thêm qua hai nghĩa tiếng Anh hàng đầu).
* Tỷ giá hối đoái được lấy từ [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, miễn phí, không cần khóa, cập nhật hằng ngày).
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) là nguồn dự phòng.
  Hệ số chuyển đổi đơn vị được tích hợp sẵn và khớp với Máy tính Windows.

### Khi Google Translate giới hạn yêu cầu

Điểm cuối web miễn phí của Google là không chính thức và sẽ điều tiết các địa chỉ IP có nhiều lưu lượng (văn phòng thường dùng chung một địa chỉ), vì vậy không thể nâng giới hạn này.
[Hạn mức Cloud Translation](https://cloud.google.com/translate/quotas) chỉ áp dụng cho Cloud Translation API trả phí, dùng khóa,
vốn không có dữ liệu từ điển hay từ đồng nghĩa. Thay vào đó, Milon tự xử lý giới hạn này:

* **Bộ nhớ đệm:** các lần tra cứu được ghi nhớ trong `%APPDATA%\Milon\cache.json` (tối đa 1.500 mục, trong 30 ngày), nhờ vậy các từ lặp lại không
  phải gọi Google thêm lần nữa. Chế độ Từ điển đồng nghĩa gửi tối đa 3 yêu cầu cho mỗi từ.
* **Thời gian chờ:** sau khi Google từ chối, Milon ngừng gửi yêu cầu đến Google trong 2 phút (thời gian này tăng gấp đôi, tối đa 30 phút, nếu Google vẫn tiếp tục từ chối).
* **Nguồn dự phòng**, được dùng tự động theo thứ tự sau:
  1. **Azure Translator**, nếu bạn thêm khóa của riêng mình trong **Cài đặt → Nguồn dịch**.
     Gói F0 miễn phí bao gồm 2 triệu ký tự mỗi tháng. Dịch vụ này dịch được mọi ngôn ngữ; tra cứu từ điển hoạt động
     giữa tiếng Anh và khoảng 50 ngôn ngữ. Bạn cũng có thể đặt Azure làm nguồn chính.
  2. **[Wiktionary](https://en.wiktionary.org)** thông qua [freedictionaryapi.com](https://freedictionaryapi.com) (miễn phí, không cần khóa,
     1.000 yêu cầu mỗi giờ) cho từ đơn và cụm từ ngắn khi một bên là tiếng Anh: nghĩa tiếng Anh của các từ trong
     ngôn ngữ khác, cùng với định nghĩa, từ đồng nghĩa và bản dịch tiếng Anh. Các từ đã biến tố (ví dụ `casas`) được tra cứu
     theo dạng gốc.
     Nội dung của Wiktionary được cấp phép theo [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); cửa sổ bật lên có liên kết đến trang nguồn.
  3. **[MyMemory](https://mymemory.translated.net)** (miễn phí, không cần khóa) cho các câu, cho các cặp ngôn ngữ không có tiếng Anh và cho
     những từ mà Wiktionary không dịch được. Dịch vụ này cho phép 5.000 ký tự mỗi ngày, hoặc 50.000 nếu bạn nhập địa chỉ email trong Cài đặt.
* Chân trang của cửa sổ bật lên cho biết nguồn nào đã trả kết quả (ví dụ *Nguồn dịch: Wiktionary · MyMemory*). Bạn chỉ nhận được thông báo lỗi khi tất cả các nguồn đều thất bại.

#### Lấy khóa Azure Translator miễn phí

1. Trong [Azure portal](https://portal.azure.com), chọn **Create a resource → Translator**.
2. Chọn gói giá **Free F0** và một khu vực (hoặc Global).
3. Mở trang **Keys and Endpoint** của tài nguyên và sao chép **Key 1** cùng **Location/Region**.
4. Dán chúng vào **Cài đặt → Nguồn dịch** và nhấp **Kiểm tra khóa**.

Khóa được lưu ở dạng mã hóa cho tài khoản người dùng Windows của bạn (DPAPI), không phải dạng văn bản thuần.

## Biên dịch từ mã nguồn

Yêu cầu .NET 10 SDK trên Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** kiểm tra các bảng chuỗi giao diện, phát hành một tệp `Milon.exe` đơn lẻ, độc lập (self-contained), chạy
  bài tự kiểm tra ngoại tuyến và tạo gói MSI.
  Gói MSI được tạo bằng [WiX Toolset](https://wixtoolset.org) v5, công cụ mà `dotnet build` tự động tải xuống.
  Mã nguồn của trình cài đặt nằm trong `installer\`. Biểu tượng ứng dụng `assets\Milon.ico` được vẽ bởi `IconFactory.cs`; sau khi thay đổi
  thiết kế, hãy tạo lại biểu tượng bằng `Milon.exe --export-icon assets\Milon.ico` (hoặc xóa tệp đó rồi chạy lại script).
* **CI:** GitHub Actions tạo gói MSI ở mỗi lần push lên `main` (xem `.github/workflows/ci.yml`).
* **Phát hành:** tăng `<Version>` trong `Milon.csproj`, cập nhật `CHANGELOG.md`, `README.md` và các README đã dịch trong
  `README\`, biên dịch, rồi chạy `gh release create vX.Y dist\Milon-X.Y-x64.msi`. Các gói MSI mới hơn sẽ nâng cấp trực tiếp bản cài đặt cũ.
* **Tự kiểm tra:** còn kết xuất ngoài màn hình mọi kiểu cửa sổ bật lên, cùng cửa sổ bật lên và mọi tab Cài đặt ở cả 21 ngôn ngữ giao diện
  (kiểm tra để không có gì bị cắt mất và các ô chọn đơn vị của bộ chuyển đổi thẳng hàng). `--snapshots <folder>` lưu chúng thành tệp PNG.
* **Chuỗi giao diện:** văn bản hiển thị cho người dùng được viết bằng tiếng Anh bên trong `L.T("…")` / `L.F("…", args)` (xem `Localization.cs`).
  Sau khi thêm hoặc thay đổi chuỗi, hãy chạy `./i18n/Update-Strings.ps1 -Translate`: script này cập nhật danh mục tiếng Anh
  (`i18n\en.json`) và dịch máy các chuỗi mới sang 20 ngôn ngữ còn lại (được đánh dấu `"reviewed": false`).
  Khi không có `-Translate`, script chỉ báo cáo những gì còn thiếu; `-Check` làm quá trình biên dịch thất bại khi có bảng chưa được cập nhật.

### Tệp

* **Nhật ký tự kiểm tra:** `%APPDATA%\Milon\selftest.log` (thêm `--offline` để bỏ qua các bước kiểm tra mạng).
* **Cài đặt và lỗi:** `%APPDATA%\Milon\settings.json` và `error.log` trong cùng thư mục.
* **Bộ nhớ đệm tra cứu:** `%APPDATA%\Milon\cache.json`. Có thể xóa tệp này một cách an toàn.
* **Nâng cấp từ Instant Translator:** các thiết lập trong thư mục cũ `%APPDATA%\InstantTranslator` được sao chép sang trong lần khởi động đầu tiên.

## Hạn chế đã biết

* Không thể đọc các ứng dụng chạy với quyền quản trị, trừ khi Milon cũng chạy với quyền quản trị.
* Văn bản thuộc các hệ chữ không có OCR của Windows (tiếng Hebrew, tiếng Thái, các hệ chữ Ấn Độ…) không thể được đọc bên trong hình ảnh và tệp PDF chỉ chứa hình ảnh.
* Tính năng nhận diện đơn vị bao quát các ký hiệu thông dụng, mã tiền tệ và cách viết đơn vị. Hãy dùng các danh sách thả xuống cho những gì nó không nhận diện được.
* Các cặp ngôn ngữ không có tiếng Anh không có mục từ điển (Google không cung cấp) và, khi Google giới hạn yêu cầu,
  chỉ có bản dịch từ MyMemory.
* Các bản dịch giao diện ngoài tiếng Anh đều do máy dịch; mọi góp ý chỉnh sửa đều được hoan nghênh.

## Lộ trình

* Trình cài đặt được ký mã

## Giấy phép

[MIT](../LICENSE). Milon gửi văn bản bạn tra cứu đến Google Translate và Datamuse (và, khi cần, đến Azure Translator,
freedictionaryapi.com và MyMemory), đồng thời tải tỷ giá hối đoái từ các dịch vụ được liệt kê trong mục [Nguồn dữ liệu](#data-sources).
Các điều khoản riêng của những dịch vụ đó sẽ được áp dụng. Dữ liệu từ điển từ Wiktionary được cấp phép theo CC BY-SA 4.0.
