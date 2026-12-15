# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · **한국어** · [मराठी](README.mr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon**(히브리어로 '사전'이라는 뜻)은 Windows 트레이에 상주하는 작은 유틸리티입니다. 클릭 한 번으로 **어떤 두 언어 사이든**
번역하고, **유의어 사전**을 보여 주며, Windows 계산기처럼 가격과 측정값을 **변환**합니다. UI는
21개 언어로 제공됩니다.

현재 버전: **2.2** ([CHANGELOG](../CHANGELOG.md) 참조).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Milon 팝업: 'happy'를 히브리어로 번역한 모습, 브리지 스타일" width="440">

## 설치

[Releases](https://github.com/elSagie/Milon/releases) 페이지에서 최신 **Milon-x.y-x64.msi**를 다운로드해 실행하세요.

* **관리자 권한이나 .NET이 필요 없음:** 현재 사용자 계정에 `%LocalAppData%\Programs\Milon` 경로로 설치되며, 시작 메뉴 바로 가기도 만들어집니다.
* **SmartScreen:** 설치 프로그램은 아직 코드 서명되지 않았습니다. Windows SmartScreen 경고가 표시되면 **추가 정보 → 실행**을 선택하세요.
* **제거:** **설정 → 앱 → 설치된 앱 → Milon**에서 제거하세요. 이때 *Windows 시작 시 실행* 항목도 함께 삭제됩니다.

## 사용법

| 작업 | 기본 단축키 |
|---|---|
| 선택한 텍스트 번역 | **Ctrl+F10** |
| 선택한 텍스트의 유의어 사전(같은 언어) | **Ctrl+F11** |
| 마우스 포인터 아래 단어 번역 | **Ctrl+오른쪽 클릭** |
| 마우스 포인터 아래 단어의 유의어 사전 | **Ctrl+Shift+오른쪽 클릭** |
| 숫자, 가격 또는 측정값 변환 | `$25`, `100 ₪`, `5 km`, `72°F` 등에 같은 단축키 사용 |
| 직접 검색 | 트레이 아이콘을 왼쪽 클릭하고 프레임에 단어를 입력한 뒤 Enter 키 누르기 |
| 변환기 | 트레이 아이콘 → **변환기…** 또는 팝업의 **변환** 탭 |

네 가지 단축키는 모두 **설정**(트레이 아이콘 → 설정… 또는 팝업의 톱니바퀴 아이콘)에서 변경하거나 끌 수 있습니다.
설정에는 **언어 및 단축키**, **동작 및 변환기**, **번역 소스**, **소개**(버전, 링크, 데이터 소스, 버그 보고서에
복사해 넣을 시스템 정보)의 네 탭이 있습니다.

* 번역 방향은 자동으로 정해집니다. **내 언어**로 된 텍스트는 **다른 언어**로 번역되고, 다른 언어(또는 제3의 언어)로
  된 텍스트는 내 언어로 번역됩니다. [언어](#languages)를 참조하세요.
* **번역 모드**에서는 번역문, 음역(비라틴 문자의 경우), 사전 뜻풀이(역번역 포함), 원문 언어의 유의어를 보여 주며,
  한쪽이 영어일 때는 번역어의 유의어도 보여 줍니다.
* **유의어 사전 모드**에서는 같은 언어의 유의어를 보여 주며, 영어의 경우 반의어와 (가능한 경우) 정의도 함께 보여 줍니다.
* 팝업의 아무 단어나 클릭하면 그 단어를 찾아봅니다. **←**(또는 Alt+Left)로 뒤로 이동하고, 핀을 누르면 팝업이 열린 상태로 유지됩니다.
* 프레임 양쪽의 **언어 이름**을 클릭하면 원문 언어를 바로잡거나 다른 언어로 번역할 수 있습니다.
* 하단에는 응답한 서비스 이름(예: *번역 출처: Google Translate*)이 표시되며, 텍스트를 Google Translate, Morfix(히브리어가
  관련된 경우), Thesaurus.com(영어) 또는 Wiktionary에서 여는 링크가 있습니다.

<a name="languages"></a>

## 언어

**설정 → 언어**에서 언어 쌍을 지정합니다.

| 설정 | 기본값 | 의미 |
|---|---|---|
| **내 언어** | Windows 표시 언어 | 내 언어가 아닌 언어로 찾아본 모든 내용이 이 언어로 번역됩니다 |
| **다음으로 번역** | 영어(내 언어가 영어라면 여기서 원하는 언어를 선택하세요) | 내 언어로 된 텍스트가 이 언어로 번역됩니다 |
| **Milon의 언어** | 내 언어와 동일 | 메뉴, 팝업, 설정 창에 쓰이는 언어 |

* **지원 범위:** Google Translate가 지원하는 모든 언어(약 130개). 그중 21개 언어는 완전히 지원됩니다. 영어, 중국어,
  힌디어, 스페인어, 아랍어, 프랑스어, 벵골어, 포르투갈어, 러시아어, 인도네시아어, 우르두어, 독일어, 일본어, 마라티어, 텔루구어,
  튀르키예어, 타밀어, 베트남어, 한국어, 이탈리아어, 히브리어입니다. 완전 지원이란 언어 감지가 최적화되어 있고, 해당 문자를 위한
  Windows 글꼴이 있으며, UI 번역이 제공된다는 뜻입니다.
* **감지는 로컬에서 즉시 이루어집니다:** 대부분은 문자 체계(히브리 문자, 키릴 문자, 데바나가리 문자, 가나…)로 판별됩니다.
  같은 문자를 쓰는 언어들은 특징적인 글자와 가장 흔한 단어로 구별합니다(`¿Dónde está?`는 스페인어).
  판단이 애매한 경우(`casa`처럼 단어 하나만 있을 때)에는 같은 요청 안에서 Google이 언어를 감지합니다. 텍스트가 대상 언어로
  밝혀진 경우에만 반대 방향으로 한 번 더 요청을 보냅니다.
* **언어 쌍별 제공 기능:** 한쪽이 영어이면 전체 사전, 양쪽 언어의 유의어, 정의를 모두 얻을 수 있습니다. 영어가 없는 쌍(예:
  스페인어 → 일본어)에서는 번역문과 원문 언어의 유의어를 제공합니다. 이 유의어를 위해 Milon은 영어로 추가 요청을 한 번
  병렬로 보내므로 팝업이 느려지지는 않지만, Google 무료 할당량은 조금 더 빨리 소모됩니다. 반의어는 영어만 지원합니다.
* **오른쪽에서 왼쪽으로 쓰는 언어:** 히브리어, 아랍어, 우르두어, 페르시아어 등 오른쪽에서 왼쪽으로 쓰는 텍스트는 그 방향대로
  표시됩니다. UI 언어가 히브리어, 아랍어 또는 우르두어이면 팝업과 설정 창 전체가 좌우 반전됩니다.
* **UI 번역:** 영어 텍스트가 원본이며, 나머지 20개 언어는 기계 번역(`i18n\<code>.json`)으로 검토를 환영합니다.
  통화 이름은 Windows에서 가져오므로 영어로 표시됩니다.
* 이 페이지는 기준 버전인 [영어 README](../README.md)를 번역한 것입니다.

## 변환기

**변환** 탭은 Windows 계산기의 변환기처럼 동작하며, 같은 13개 범주를 제공합니다.
통화, 부피, 길이, 무게 및 질량, 온도, 에너지, 면적, 속도, 시간, 전력, 데이터, 압력, 각도.

* **자동 감지:** 숫자에 단축키를 사용하면 번역기 대신 변환기가 열립니다.
  숫자 옆의 단위나 통화를 영어 또는 히브리어로 인식합니다. `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` 등.
  * **가격**은 본국 통화로 변환되며, 본국 통화로 된 가격은 USD로 변환됩니다.
  * **측정값**은 미터법/야드파운드법의 대응 단위로 변환됩니다(km → 마일, °C → °F, kg → lb...).
  * **숫자만 있는 경우**에는 계산기처럼 마지막으로 선택한 범주와 단위를 사용합니다.
* **패널:** 범주와 변환 전/후 단위를 고르고, 값을 입력하고, 단위를 맞바꾸고, 다른 모든 단위(또는 주요 통화)로 환산한 값을
  확인할 수 있습니다. 값을 클릭하면 그 단위가 대상 단위가 됩니다. Ctrl+C 또는 복사 버튼으로 결과를 복사합니다.
* **양방향 환율:** 결과에는 `1 USD = 3.3244 ILS`가, 입력값에는 반대 방향인 `1 ILS = 0.3008 USD`가 표시됩니다
  (소수점 넷째 자리까지 반올림).
* **환율:** 계산기처럼 하루에 한 번 자동으로 업데이트됩니다. 지금 바로 새로 고치려면 **환율 업데이트**를 클릭하세요.
  마지막 환율은 `%APPDATA%\Milon\rates.json`에 캐시되므로 오프라인에서도 통화 변환이 가능합니다.
* **설정 → 동작 및 변환기:** 본국 통화(기본값: Windows 지역의 통화)를 지정하고, 숫자 자동 감지를 끌 수
  있습니다.

## 팝업 스타일

팝업은 찾아본 단어와 그 번역을 하나의 분할된 프레임 안에 나란히 보여 줍니다.
변환기에서는 프레임에 입력값과 결과가 표시되며, 가운데 배지를 누르면 단위가 맞바뀝니다.
긴 문장은 위아래로 배치됩니다. 원문이 위, 번역문이 아래입니다. 프레임 아래 목록의 단어는 해당 언어가 속한
프레임 쪽과 같은 색으로 표시됩니다.

**설정 → 팝업 스타일**에서 네 가지 모양을 고를 수 있으며, 각각 라이트와 다크 버전이 있습니다.

| 스타일 | 모양 |
|---|---|
| **브리지**(기본값) | 원문은 청록색, 대상은 보라색인 두 개의 컬러 타일이 화살표 배지로 연결됨 |
| **사전 페이지** | 종이 색조, 세리프체 표제어, 가는 구분선이 있는 이중선 프레임 |
| **티켓** | 점선 절취선, 홈, 기울어진 `EN → HE` 스탬프, 검은색 헤더가 있는 티켓 반권 |
| **클래식** | 1.0의 단순한 모양: 단어 아래에 번역, 타일·태그·로고 없음, 무채색 단어 칩 |

| 브리지 | 사전 페이지 | 티켓 | 클래식 |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **더 많은 스크린샷:** 모든 스타일, 화면, 테마는 [`design/snapshots`](../design/snapshots)에 있습니다.
  로컬에서 `design\snapshots.html`을 열면 전환 가능한 갤러리로 볼 수 있습니다.
* **스크린샷 다시 생성:** `Milon.exe --selftest --offline --snapshots design\snapshots`를 실행하세요.
* **원본 목업:** `design\popup-mockup.html`.

## 다크 모드

**설정 → 테마**에서 **시스템**(기본값), **밝게** 또는 **어둡게**을 선택할 수 있습니다.
**시스템**을 선택하면 앱이 Windows 설정(*설정 → 개인 설정 → 색 → 기본 앱 모드 선택*)을 따르며,
설정을 바꾸면 즉시 전환됩니다.

* **팝업:** 팝업 스타일마다 고유한 라이트 및 다크 색상표가 있습니다.
* **설정 창:** WPF의 기본 Windows 11(Fluent) 테마를 사용하며 제목 표시줄이 어둡게 표시됩니다.
* **트레이 메뉴:** WinForms 시스템 색 모드를 사용합니다.

## 텍스트를 가져오는 방법

1. **UI Automation**: 선택 영역이나 커서 아래 단어를 직접 읽으며(Word, Edge, 메모장, 대부분의 최신 앱), 부작용이 없습니다.
   링크, 버튼, 레이블의 텍스트도 읽습니다. 브라우저(Chrome, Edge, Firefox, Electron 앱)는 처음 요청을 받았을 때 비로소
   접근성 데이터를 만들기 때문에, 브라우저에서 아직 아무것도 얻지 못하면 Milon이 잠시 후 다시 요청합니다.
2. **Ctrl+C**(키보드 단축키): 선택 영역을 복사한 다음 클립보드를 원래대로 복원합니다. 터미널에서는 Ctrl+C가 실행 중인 프로그램을 중단시키므로 이 단계를 건너뜁니다.
3. **OCR**(선택 사항, 기본적으로 켜짐): Windows에 내장된 기기 내 OCR로 화면에서 단어를 읽습니다. 이미지 속 텍스트,
   스캔한 PDF, 텍스트를 노출하지 않는 앱에 사용됩니다. 커서 주변 화면은 단축키를 누르는 순간 캡처되며 메모리에만
   보관됩니다. OCR은 위 단계에서 아무것도 찾지 못했을 때만 실행되며 약 10–50 ms가 걸립니다.
   Windows OCR이 설치된 언어(영어와 대부분의 유럽 언어, 러시아어, 중국어, 일본어, 한국어…)를 읽을 수 있습니다.
   Windows에는 히브리어, 태국어, 인도계 문자용 OCR이 없으며, Windows가 읽지 못하는 텍스트는 추측하지 않고
   무시합니다.
4. **더블 클릭**(마우스 단축키 전용, 선택 사항): 커서 아래 단어를 선택한 다음 복사합니다. 버튼, 링크(링크 안의 텍스트 포함), 목록 항목, 파일 탐색기에서는 이 단계를 건너뜁니다.

아무것도 찾지 못하면 커서 아래에 무엇이 있었는지 설명하는 한 줄(텍스트 자체는 절대 기록하지 않음)이 `error.log`에 기록되어, Milon이 읽지 못하는 앱을 진단하는 데 도움이 됩니다.

<a name="data-sources"></a>

## 데이터 소스

* 번역, 사전, 유의어, 정의는 Google Translate 웹 엔드포인트(무료, 키 불필요)에서 가져옵니다.
* 추가 영어 유의어와 반의어는 [Datamuse](https://www.datamuse.com/api/)(무료, 키 불필요)에서 가져옵니다.
* 다른 언어의 유의어는 찾아본 단어와 영어 뜻을 공유하는 단어들로부터 도출합니다
  (유의어 사전 모드에서는 상위 두 개의 영어 뜻을 통해서도 확장합니다).
* 환율은 [ExchangeRate-API](https://www.exchangerate-api.com)(`open.er-api.com`, 무료, 키 불필요, 매일 업데이트)에서 가져옵니다.
  [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api)가 대체 소스입니다.
  단위 환산 계수는 앱에 내장되어 있으며 Windows 계산기와 일치합니다.

### Google Translate가 요청을 제한할 때

Google의 무료 웹 엔드포인트는 비공식이며 요청이 많은 IP 주소(사무실은 하나를 공유하는 경우가 많음)를 제한하므로, 그 한도를 늘릴 수 없습니다.
[Cloud Translation 할당량](https://cloud.google.com/translate/quotas)은 키 기반의 유료 Cloud Translation API에만 적용되며,
이 API에는 사전이나 유의어 데이터가 없습니다. 대신 Milon이 다음과 같이 한도에 대처합니다.

* **캐시:** 검색 결과는 `%APPDATA%\Milon\cache.json`에 저장되므로(최대 1,500개 항목, 30일) 같은 단어를 다시 찾아도
  Google을 다시 호출하지 않습니다. 유의어 사전 모드는 단어당 최대 3번 요청합니다.
* **대기 시간:** Google이 요청을 거부하면 Milon은 2분 동안 Google에 요청하지 않습니다(계속 거부하면 최대 30분까지 두 배씩 늘어남).
* **백업 소스**는 다음 순서로 자동 사용됩니다.
  1. **Azure Translator**: **설정 → 번역 소스**에 직접 발급받은 키를 추가한 경우.
     무료 F0 계층에는 매월 200만 자가 포함됩니다. 모든 언어를 번역하며, 사전 검색은 영어와 약 50개 언어
     사이에서 작동합니다. Azure를 주요 소스로 지정할 수도 있습니다.
  2. [freedictionaryapi.com](https://freedictionaryapi.com)(무료, 키 불필요, 시간당 1,000회 요청)을 통한
     **[Wiktionary](https://en.wiktionary.org)**: 한쪽이 영어일 때 단일 단어와 짧은 구에 사용됩니다. 다른 언어
     단어의 영어 뜻과 영어 단어의 정의, 유의어, 번역을 제공합니다. 굴절된 단어(예: `casas`)는 기본형으로
     찾아봅니다.
     Wiktionary 콘텐츠는 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 라이선스를 따르며, 팝업에서 원본 페이지로 연결됩니다.
  3. **[MyMemory](https://mymemory.translated.net)**(무료, 키 불필요): 문장, 영어가 없는 언어 쌍, Wiktionary가
     번역하지 못하는 단어에 사용됩니다. 하루 5,000자까지 허용되며, 설정에 이메일 주소를 입력하면 50,000자까지 허용됩니다.
* 팝업 하단에 응답한 소스가 표시됩니다(예: *번역 출처: Wiktionary · MyMemory*). 모든 소스가 실패한 경우에만 오류가 표시됩니다.

#### 무료 Azure Translator 키 발급받기

1. [Azure portal](https://portal.azure.com)에서 **리소스 만들기 → Translator**를 선택합니다.
2. **Free F0** 가격 책정 계층과 지역(또는 Global)을 선택합니다.
3. 리소스의 **키 및 엔드포인트** 페이지를 열고 **키 1**과 **위치/지역**을 복사합니다.
4. **설정 → 번역 소스**에 붙여 넣고 **키 테스트**를 클릭합니다.

키는 일반 텍스트가 아니라 Windows 사용자 계정 기준으로 암호화되어(DPAPI) 저장됩니다.

## 소스에서 빌드하기

Windows 10/11에 .NET 10 SDK가 필요합니다.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** UI 문자열 테이블을 검사하고, 자체 포함형 단일 파일 `Milon.exe`를 게시하고, 오프라인
  자체 테스트를 실행한 뒤 MSI를 빌드합니다.
  MSI는 [WiX Toolset](https://wixtoolset.org) v5로 빌드되며, `dotnet build`가 이를 자동으로 다운로드합니다.
  설치 프로그램 소스는 `installer\`에 있습니다. 앱 아이콘 `assets\Milon.ico`는 `IconFactory.cs`가 그립니다. 디자인을
  변경한 후에는 `Milon.exe --export-icon assets\Milon.ico`로 다시 만드세요(또는 아이콘 파일을 삭제하고 스크립트를 다시 실행하세요).
* **CI:** GitHub Actions가 `main`에 푸시할 때마다 MSI를 빌드합니다(`.github/workflows/ci.yml` 참조).
* **릴리스:** `Milon.csproj`의 `<Version>`을 올리고, `CHANGELOG.md`, `README.md`, `README\`의 번역된 README들을
  업데이트하고, 빌드한 다음 `gh release create vX.Y dist\Milon-X.Y-x64.msi`를 실행합니다. 새 MSI는 기존 설치를 그 자리에서 업그레이드합니다.
* **자체 테스트:** 모든 팝업 스타일과, 21개 UI 언어 전체에 대해 팝업과 모든 설정 탭을 화면 밖에서 렌더링합니다
  (잘리는 부분이 없는지, 변환기의 단위 선택기가 가지런히 정렬되는지 확인). `--snapshots <folder>`를 지정하면 PNG로 저장합니다.
* **UI 문자열:** 사용자에게 보이는 텍스트는 `L.T("…")` / `L.F("…", args)` 안에 영어로 작성합니다(`Localization.cs` 참조).
  문자열을 추가하거나 변경한 후에는 `./i18n/Update-Strings.ps1 -Translate`를 실행하세요. 영어 카탈로그
  (`i18n\en.json`)를 업데이트하고 새 문자열을 나머지 20개 언어로 기계 번역합니다(`"reviewed": false`로 표시됨).
  `-Translate` 없이 실행하면 누락된 항목만 보고하며, `-Check`를 사용하면 테이블이 최신 상태가 아닐 때 빌드가 실패합니다.

### 파일

* **자체 테스트 로그:** `%APPDATA%\Milon\selftest.log`(네트워크 검사를 건너뛰려면 `--offline` 추가).
* **설정 및 오류:** `%APPDATA%\Milon\settings.json` 및 같은 폴더의 `error.log`.
* **검색 캐시:** `%APPDATA%\Milon\cache.json`. 삭제해도 안전합니다.
* **Instant Translator에서 업그레이드:** 이전 `%APPDATA%\InstantTranslator` 폴더의 설정이 처음 시작할 때 복사됩니다.

## 알려진 제한 사항

* 관리자 권한으로 실행 중인 앱은 Milon도 관리자 권한으로 실행하지 않으면 읽을 수 없습니다.
* Windows OCR이 없는 문자(히브리 문자, 태국 문자, 인도계 문자…)로 된 텍스트는 이미지나 이미지로만 된 PDF 안에서 읽을 수 없습니다.
* 단위 인식은 일반적인 영어(및 일부 히브리어) 표기를 지원합니다. 인식되지 않는 단위는 드롭다운 목록에서 선택하세요.
* 영어가 없는 언어 쌍에는 사전 항목이 없으며(Google이 제공하지 않음), Google이 요청을 제한할 때는
  MyMemory 번역만 제공됩니다.
* 영어 이외의 UI 번역은 기계 번역이므로 수정 제안을 환영합니다.

## 로드맵

* 코드 서명된 설치 프로그램

## 라이선스

[MIT](../LICENSE). Milon은 사용자가 찾아본 텍스트를 Google Translate와 Datamuse(필요한 경우 Azure Translator,
freedictionaryapi.com, MyMemory에도)로 전송하며, [데이터 소스](#data-sources)에 나열된 서비스에서 환율을 다운로드합니다.
해당 서비스 각각의 이용 약관이 적용됩니다. Wiktionary의 사전 데이터는 CC BY-SA 4.0 라이선스를 따릅니다.
