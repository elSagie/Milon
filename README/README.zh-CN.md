# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · **简体中文**

**Milon**（希伯来语，意为“词典”）是一款小巧的 Windows 托盘工具。只需单击，即可在**任意两种语言**之间互译，还能显示**同义词库**，
并像 Windows 计算器一样**换算**价格和度量单位。其界面提供 21 种语言版本。

当前版本：**2.2.2**（参见 [CHANGELOG](../CHANGELOG.md)）。

<img src="../design/snapshots/Bridge-light-translate.png" alt="Milon 弹出窗口：“happy”被译成希伯来语，桥样式" width="440">

## 安装

从 [Releases](https://github.com/elSagie/Milon/releases) 页面下载最新的 **Milon-x.y-x64.msi** 并运行。

* **无需管理员权限或 .NET**：为当前用户安装到 `%LocalAppData%\Programs\Milon`，并创建“开始”菜单快捷方式。
* **SmartScreen**：安装程序目前尚未进行代码签名。如果 Windows SmartScreen 发出警告，请选择**更多信息 → 仍要运行**。
* **卸载**：通过**设置 → 应用 → 已安装的应用 → Milon** 卸载。这也会删除*随 Windows 启动*项。

### 系统要求

* **Windows**：Windows 10 版本 1809 或更高版本，或 Windows 11，x64 或 ARM64 电脑。
* **.NET**：无需安装。安装程序和 Microsoft Store 版本已包含 .NET 10 运行时。只有从源代码构建时才需要 .NET 10 SDK。
* **网络连接**：用于翻译、同义词和汇率。转换器也可离线使用，采用最近一次下载的汇率。
* **可选**：从屏幕读取文字（OCR）和拼写建议使用 Windows 的内置功能，支持在 Windows 语言设置中添加的语言。

## 使用方法

| 操作 | 默认快捷键 |
|---|---|
| 翻译选中的文本 | **Ctrl+F10** |
| 查询选中文本的同义词（同一语言） | **Ctrl+F11** |
| 翻译鼠标指针下的单词 | **Ctrl+右键单击** |
| 查询鼠标指针下单词的同义词 | **Ctrl+Shift+右键单击** |
| 换算数字、价格或度量值 | 对 `$25`、`100 ₪`、`5 km`、`72°F` 等使用相同的快捷键 |
| 手动查询 | 左键单击托盘图标，在框中输入单词，然后按 Enter |
| 转换器 | 托盘图标 → **转换器...**，或弹出窗口中的**转换**选项卡 |

这四个快捷键均可在**设置**（托盘图标 → 设置...，或弹出窗口中的齿轮图标）中更改或禁用。
**设置**包含四个选项卡：**语言和快捷键**、**行为和转换器**、**翻译来源**和**关于**
（版本、链接、数据来源，以及可复制到错误报告中的系统详细信息）。

* 翻译方向是自动的：**我的语言**中的文本会被翻译成**其他语言**，而其他语言（或任何第三种语言）的文本会被翻译成
  我的语言。参见[语言](#languages)。
* **翻译模式**显示译文、音译（针对非拉丁文字）、词典释义（附回译）、源语言中的同义词，以及当其中一方为英语时
  译文的同义词。
* **同义词库模式**显示同一语言中的同义词，对英语还会显示反义词，并在可用时显示释义。
* 单击弹出窗口中的任意单词即可查询。使用 **←**（或 Alt+Left）返回，使用图钉保持弹出窗口打开。
* 单击框中任意一半的**语言名称**，可以更正源语言，或改为翻译成另一种语言。
* 页脚会注明提供结果的服务（例如 *翻译来源：Google Translate*），并提供链接，可在 Google Translate、
  Morfix（涉及希伯来语时）、Thesaurus.com（英语）或 Wiktionary 中打开该文本。

<a name="languages"></a>

## 语言

**设置 → 语言**用于设置语言对：

| 设置 | 默认值 | 含义 |
|---|---|---|
| **我的语言** | 你的 Windows 显示语言 | 你查询的所有不属于“我的语言”的内容都会被翻译成该语言 |
| **翻译成** | 英语（如果“我的语言”是英语，请在此选择你需要的语言） | “我的语言”中的文本会被翻译成该语言 |
| **Milon 的语言** | 与我的语言相同 | 菜单、弹出窗口和设置的语言 |

* **覆盖范围**：Google Translate 支持的所有语言（约 130 种）。其中 21 种语言获得完整支持：英语、中文、
  印地语、西班牙语、阿拉伯语、法语、孟加拉语、葡萄牙语、俄语、印度尼西亚语、乌尔都语、德语、日语、马拉地语、泰卢固语、
  土耳其语、泰米尔语、越南语、韩语、意大利语和希伯来语。完整支持意味着经过调优的语言检测、适用于该文字的 Windows 字体
  以及界面翻译。
* **检测在本地即时完成**：文字系统（希伯来文、西里尔文、天城文、假名……）可以判定大多数情况。使用同一文字的语言
  则通过其典型字母和最常用的词加以区分（`¿Dónde está?` 是西班牙语）。
  无法确定时（例如单个单词 `casa`），由 Google 在同一请求中检测语言。只有当文本被判定为目标语言时，
  才会反向再发送一次。
* **各语言对的功能**：其中一方为英语时，可获得完整的词典、双方的同义词以及释义。不含英语的语言对（例如
  西班牙语 → 日语）提供译文和源语言同义词。为获取这些同义词，Milon 会并行额外发送一次译成英语的请求，因此弹出窗口
  不会变慢，但 Google 免费配额的消耗会稍快一些。反义词仅支持英语。
* **从右到左**：希伯来语、阿拉伯语、乌尔都语、波斯语及其他从右到左书写的文本会从右到左显示。当界面语言为希伯来语、
  阿拉伯语或乌尔都语时，整个弹出窗口和设置窗口都会镜像显示。
* **界面翻译**：以英文文本为源；其他 20 种语言均为机器翻译（`i18n\<code>.json`），欢迎审校。
  货币名称来自 Windows，保持英文。
* 本页面译自[英文 README](../README.md)，英文版为参考版本。

## 转换器

**转换**选项卡的用法与 Windows 计算器的转换器相同，并提供相同的 13 个类别：
货币、体积、长度、重量和质量、温度、能量、面积、速度、时间、功率、数据、压力和角度。

* **自动检测**：对数字使用快捷键时，会打开转换器而不是翻译器。
  可根据符号、货币代码或常用名称识别数字旁边的单位或货币：`$`、`€`、`₪`、`ש"ח`、`USD`、`km`、`ק"מ`、`kg`、`קילו`、`°F`、`GB`、`mph` 等。
  * **价格**会换算为你的本国货币，本国货币则会换算为美元。
  * **度量值**会换算为对应的公制/英制单位（km → 英里、°C → °F、kg → lb……）。
  * **纯数字**会使用你上次选择的类别和单位，与计算器的做法相同。
* **面板**：选择类别以及源单位和目标单位，输入数值，交换单位，并查看该值在所有其他单位（或常用货币）下的结果。
  单击某个值可将其设为目标单位。按 Ctrl+C 或单击复制按钮可复制结果。
* **双向汇率**：结果处显示 `1 USD = 3.3244 ILS`，数值处则显示相反方向的 `1 ILS = 0.3008 USD`
  （四舍五入到 4 位小数）。
* **汇率**：与计算器一样，每天自动更新一次。单击**更新汇率**可立即刷新。
  最近的汇率缓存在 `%APPDATA%\Milon\rates.json` 中，因此货币换算在离线时也能使用。
* **设置 → 行为和转换器**：设置本国货币（默认为你的 Windows 区域所用的货币），并可关闭
  数字自动检测。

## 弹出窗口样式

弹出窗口在一个分隔的框中并排显示所查询的单词及其译文。
在转换器中，框内显示数值和结果，中间的徽章用于交换单位。
长句会上下堆叠：原文在上，译文在下。框下方列表中的单词，其颜色与所属语言那一半框的颜色
一致。

**设置 → 弹出样式**提供四种外观，每种都有浅色和深色两个版本：

| 样式 | 外观 |
|---|---|
| **桥**（默认） | 两个彩色色块，青色表示原文，紫色表示译文，由箭头徽章相连 |
| **词典页面** | 纸张色调、衬线体词头、带细分隔线的双线框 |
| **门票** | 票根造型，带虚线撕孔、缺口、倾斜的 `EN → HE` 印章和黑色标题栏 |
| **经典** | 朴素的 1.0 外观：单词在上、译文在下，没有色块、标签或标志，单词小块为中性色 |

| 桥 | 词典页面 | 门票 | 经典 |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **更多截图**：所有样式、视图和主题的截图都在 [`design/snapshots`](../design/snapshots) 中。
  在本地打开 `design\snapshots.html` 可查看可切换的图库。
* **重新生成截图**：运行 `Milon.exe --selftest --offline --snapshots design\snapshots`。
* **原始设计稿**：`design\popup-mockup.html`。

## 深色模式

**设置 → 主题**提供**跟随系统**（默认）、**浅色**或**深色**。
选择**跟随系统**时，应用会跟随 Windows（*设置 → 个性化 → 颜色 → 选择默认应用模式*），
并在你更改该设置时实时切换。

* **弹出窗口**：每种弹出样式都有各自的浅色和深色配色。
* **设置窗口**：使用 WPF 原生的 Windows 11（Fluent）主题，并配有深色标题栏。
* **托盘菜单**：使用 WinForms 的系统颜色模式。

## 文本获取方式

1. **UI Automation**：直接读取选中内容或光标下的单词（Word、Edge、记事本以及大多数现代应用），没有任何副作用。
   它还能读取链接、按钮和标签的文本。浏览器（Chrome、Edge、Firefox、Electron 应用）只在首次被请求时才会构建
   其辅助功能数据，因此如果浏览器暂时还没有数据，Milon 会稍后再次请求。
2. **Ctrl+C**（键盘快捷键）：复制选中内容，然后恢复你的剪贴板。在终端中会跳过此步骤，因为在终端里 Ctrl+C 会中断正在运行的程序。
3. **OCR**（可选，默认开启）：使用 Windows 内置的本地 OCR 从屏幕读取单词，适用于图片中的文本、扫描版 PDF
   以及不公开其文本的应用。按下快捷键的瞬间，会截取光标周围的屏幕区域，且仅保存在内存中。
   只有在上述步骤都找不到内容时才会运行 OCR，耗时约 10–50 毫秒。
   它可以读取已安装 Windows OCR 的语言（英语和大多数欧洲语言、俄语、中文、日语、韩语……）；
   Windows 没有针对希伯来文、泰文或印度系文字的 OCR，Windows 无法识别的文本会被忽略，
   而不会去猜测。
4. **双击**（仅限鼠标快捷键，可选）：选中光标下的单词，然后复制它。在按钮、链接（包括链接内的文本）、列表项以及资源管理器中会跳过此步骤。

如果什么也没找到，会向 `error.log` 写入一行描述光标下内容的信息（绝不包含其文本），以帮助诊断 Milon 无法读取的应用。

<a name="data-sources"></a>

## 数据来源

* 翻译、词典、同义词和释义来自 Google Translate 网页端点（免费，无需密钥）。
* 额外的英语同义词和反义词来自 [Datamuse](https://www.datamuse.com/api/)（免费，无需密钥）。
* 其他语言的同义词，是从与所查询单词共享英语含义的单词中推导出来的
  （同义词库模式还会通过排名前两位的英语含义进行扩展）。
* 汇率来自 [ExchangeRate-API](https://www.exchangerate-api.com)（`open.er-api.com`，免费，无需密钥，每日更新）。
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) 作为后备来源。
  单位换算系数为内置，与 Windows 计算器一致。

### 当 Google Translate 限制请求时

Google 的免费网页端点是非官方的，会对繁忙的 IP 地址进行限流（办公室常常共用一个 IP 地址），因此其限额无法提高。
[Cloud Translation 配额](https://cloud.google.com/translate/quotas)仅适用于付费、基于密钥的 Cloud Translation API，
而该 API 不提供词典或同义词数据。因此，Milon 采用以下方式应对这一限制：

* **缓存**：查询结果会保存在 `%APPDATA%\Milon\cache.json` 中（最多 1,500 条，保留 30 天），因此重复查询的单词
  不会再次调用 Google。同义词库模式每个单词最多发送 3 个请求。
* **冷却**：Google 拒绝请求后，Milon 会在 2 分钟内停止向其发送请求（如果 Google 持续拒绝，冷却时间会逐次加倍，最长 30 分钟）。
* **备用来源**，按以下顺序自动使用：
  1. **Azure Translator**，前提是你在**设置 → 翻译来源**中添加了自己的密钥。
     免费的 F0 层级每月包含 200 万个字符。它可以翻译所有语言；词典查询支持英语与约 50 种语言
     之间的互查。你也可以将 Azure 设为主要来源。
  2. **[Wiktionary](https://en.wiktionary.org)**，通过 [freedictionaryapi.com](https://freedictionaryapi.com) 访问（免费，无需密钥，
     每小时 1,000 个请求），在其中一方为英语时用于单个单词和短语：其他语言单词的英语含义，
     以及英语的释义、同义词和翻译。屈折变化的单词（例如 `casas`）会按其原形
     查询。
     Wiktionary 的内容采用 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 许可；弹出窗口会链接到来源页面。
  3. **[MyMemory](https://mymemory.translated.net)**（免费，无需密钥），用于句子、不含英语的语言对，以及
     Wiktionary 无法翻译的单词。它每天允许 5,000 个字符；如果你在设置中填写电子邮件地址，则可提高到 50,000 个字符。
* 弹出窗口页脚会显示提供结果的来源（例如 *翻译来源：Wiktionary · MyMemory*）。只有当所有来源都失败时，你才会看到错误。

#### 获取免费的 Azure Translator 密钥

1. 在 [Azure 门户](https://portal.azure.com)中，选择**创建资源 → Translator**。
2. 选择 **Free F0** 定价层和一个区域（或“全局”）。
3. 打开该资源的**密钥和终结点**页面，复制**密钥 1** 和**位置/区域**。
4. 将它们粘贴到**设置 → 翻译来源**中，然后单击**测试密钥**。

密钥会针对你的 Windows 用户加密存储（DPAPI），而不是以明文形式保存。

## 从源代码构建

需要 Windows 10/11 上的 .NET 10 SDK。

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`**：检查界面字符串表，发布自包含的单文件 `Milon.exe`，运行
  离线自检并构建 MSI。
  MSI 使用 [WiX Toolset](https://wixtoolset.org) v5 构建，`dotnet build` 会自动下载它。
  安装程序源文件位于 `installer\`。应用图标 `assets\Milon.ico` 由 `IconFactory.cs` 绘制；修改
  设计后，请使用 `Milon.exe --export-icon assets\Milon.ico` 重新生成它（或删除该文件后重新运行脚本）。
* **CI**：GitHub Actions 会在每次推送到 `main` 时构建 MSI（参见 `.github/workflows/ci.yml`）。
* **发布**：提升 `Milon.csproj` 中的 `<Version>`，更新 `CHANGELOG.md`、`README.md` 以及 `README\` 中
  已翻译的 README，进行构建，然后运行 `gh release create vX.Y dist\Milon-X.Y-x64.msi`。较新的 MSI 会就地升级旧的安装。
* **自检**：还会在屏幕外渲染每种弹出样式，以及全部 21 种界面语言下的弹出窗口和每个设置选项卡
  （检查没有内容被截断，且转换器的单位选择器排列整齐）。`--snapshots <folder>` 会将它们保存为 PNG。
* **界面字符串**：用户可见的文本以英文写在 `L.T("…")` / `L.F("…", args)` 中（参见 `Localization.cs`）。
  添加或修改字符串后，运行 `./i18n/Update-Strings.ps1 -Translate`：它会更新英文目录
  （`i18n\en.json`），并将新字符串机器翻译成其他 20 种语言（标记为 `"reviewed": false`）。
  不带 `-Translate` 时，它只报告缺失的内容；使用 `-Check` 时，如果字符串表已过期，构建会失败。

### 文件

* **自检日志**：`%APPDATA%\Milon\selftest.log`（添加 `--offline` 可跳过网络检查）。
* **设置和错误**：`%APPDATA%\Milon\settings.json`，以及同一文件夹中的 `error.log`。
* **查询缓存**：`%APPDATA%\Milon\cache.json`。可以放心删除。
* **从 Instant Translator 升级**：首次启动时，会复制旧 `%APPDATA%\InstantTranslator` 文件夹中的设置。

## 已知限制

* 除非 Milon 也以管理员身份运行，否则无法读取以管理员身份运行的应用。
* 对于没有 Windows OCR 支持的文字（希伯来文、泰文、印度系文字……），无法读取图片和纯图片 PDF 中的文本。
* 单位识别涵盖常见符号、货币代码和单位写法。对于无法识别的内容，请使用下拉列表。
* 不含英语的语言对没有词典条目（Google 不提供），并且在 Google 限制请求时，
  只有 MyMemory 的译文。
* 除英语外的界面翻译均为机器翻译，欢迎指正。

## 路线图

* 经过代码签名的安装程序

## 许可证

[MIT](../LICENSE)。Milon 会将你查询的文本发送到 Google Translate 和 Datamuse（必要时还会发送到 Azure Translator、
freedictionaryapi.com 和 MyMemory），并从[数据来源](#data-sources)中列出的服务下载汇率。
这些服务各自的条款同样适用。来自 Wiktionary 的词典数据采用 CC BY-SA 4.0 许可。
