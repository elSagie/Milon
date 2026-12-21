# Milon launch playbook

The repository now builds, signs (once approved) and publishes Milon on every channel. This page lists what only the
owner can do (accounts, approvals, posts), in order, with ready-to-paste text. Steps marked **once** are one-time setup.

**Channels at a glance**

| Channel | Cost | Signing | Updates | Status |
|---|---|---|---|---|
| Microsoft Store (MSIX) | Free individual account | Microsoft signs it | Automatic | Package ready (`dist\Milon-<version>.msixbundle`), account needed |
| GitHub Releases (MSI x64 + ARM64) | Free | SignPath Foundation (free, after approval) | In-app notice | Workflow ready, SignPath application needed |
| winget (`EliSagie.Milon`) | Free | Not required | `winget upgrade` | Manifest script ready, first PR needed |
| Website (GitHub Pages) | Free | n/a | Follows releases | Workflow ready, Pages must be turned on |

---

## 0. Before going public (once)

* **Employer guidance:** as a Microsoft employee, check the internal guidance on personal projects and open-source
  releases before a wide launch (your manager and the open-source office can confirm). Things worth confirming: publishing
  a free app in the Microsoft Store as an individual, and a product that overlaps with Microsoft Translator.
  Use personal accounts and e-mail, and avoid anything that suggests Microsoft endorses Milon.
* **Google endpoint:** Milon uses Google Translate's free web endpoint, which is unofficial. Requests come from each
  user's own PC, and Milon falls back to Wiktionary, MyMemory and the user's own Azure key, but Google could change or
  throttle it. Keep an eye on issues after the launch spike.
* **Accounts:** turn on two-factor authentication on GitHub (SignPath requires it).

## 1. Ship version 2.2.2

1. Review and commit the changes, then tag the release:

   ```powershell
   git add -A
   git commit -m "Milon 2.2.2: Store package, ARM64, update notices, release workflow"
   git push
   git tag v2.2.2
   git push origin v2.2.2
   ```

2. The **Release** workflow builds the x64 and ARM64 MSIs and the Store bundle, and creates a **draft** release.
   Open <https://github.com/elSagie/Milon/releases>, check the notes, and click **Publish release**.
3. Download the `store-package` artifact from the workflow run (it holds `Milon-2.2.2.msixbundle`) for step 3.

## 2. GitHub repository (once)

```powershell
gh repo edit elSagie/Milon `
  --description "Free on-click translator for any language, thesaurus and unit/currency converter for Windows" `
  --homepage "https://elsagie.github.io/Milon/" `
  --add-topic translator,translation,dictionary,thesaurus,windows,windows-11,tray-app,wpf,dotnet,currency-converter,unit-converter,hebrew,babylon-alternative,i18n
gh label create translation --color 0E8A16 --description "UI translation corrections"
gh api -X POST repos/elSagie/Milon/pages -f build_type=workflow     # GitHub Pages from Actions
gh api -X PUT repos/elSagie/Milon/private-vulnerability-reporting   # used by SECURITY.md
```

Then run the **Website** workflow once (Actions → Website → Run workflow). The site is
<https://elsagie.github.io/Milon/>. Optionally enable **Discussions** for questions and ideas.

## 3. Microsoft Store (once, then each release)

### Account and name

1. Register as an individual developer at <https://storedeveloper.microsoft.com> (free for individuals; it asks for an
   ID check).
2. In Partner Center → **Apps and games** → **New product** → **MSIX or PWA app**, reserve the name **Milon**.
   If it's taken, reserve e.g. **Milon Translator** and change `<DisplayName>` and `DisplayName=` in
   `packaging\AppxManifest.xml` to exactly that name.
3. Open **Product management → Product identity** and copy *Package/Identity/Name*, *Package/Identity/Publisher* and
   *Package/Properties/PublisherDisplayName* into `packaging\store-identity.json`. Commit it; the next build uses it.
   (The bundle from step 1 used placeholder values, so rebuild with `./packaging/build-msix.ps1` or tag again.)

### Optional: test the package locally

```powershell
# A test certificate whose subject matches the Publisher in store-identity.json (never commit it).
$cert = New-SelfSignedCertificate -Type Custom -Subject "CN=Eli Sagie" -KeyUsage DigitalSignature `
  -FriendlyName "Milon test package" -CertStoreLocation Cert:\CurrentUser\My `
  -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")
Export-Certificate -Cert $cert -FilePath $env:TEMP\milon-test.cer
# In an administrator PowerShell: trust it for package installs.
Import-Certificate -FilePath $env:TEMP\milon-test.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople

./packaging/build-msix.ps1 -Runtime win-x64 -CertificateThumbprint $cert.Thumbprint
Add-AppxPackage .\dist\Milon-2.2.2-x64.msix
```

Check: the tray menu has no **Check for updates…**, **Start with Windows** appears in Task Manager → Startup apps when
turned on, and **Open data folder** opens `...\Packages\<package>\LocalState`. Remove the test package and certificate
afterwards.

### Submission

| Field | Value |
|---|---|
| Pricing | Free, all markets |
| Category | Productivity (alternative: Books & reference) |
| Privacy policy URL | `https://github.com/elSagie/Milon/blob/main/PRIVACY.md` |
| Website | `https://elsagie.github.io/Milon/` |
| Support contact | `https://github.com/elSagie/Milon/issues` |
| Age rating | Complete the questionnaire: no user-generated content, no purchases; it sends looked-up text to online services |
| Packages | Upload `Milon-<version>.msixbundle` |
| Search terms (up to 7) | translator · dictionary · thesaurus · translate · Hebrew · currency converter · Babylon |

**Restricted capability (runFullTrust), certification notes:**

> Milon is a desktop (Win32/WPF) tray app, published as open source at https://github.com/elSagie/Milon. It needs
> runFullTrust because it translates the word under the mouse or the selected text in other apps: it registers
> global keyboard shortcuts (RegisterHotKey), a low-level mouse hook that only reacts to the user's chosen
> Ctrl+click combination, and reads the text through UI Automation (falling back to a simulated Ctrl+C that restores
> the clipboard). It doesn't log keys or screen contents and has no telemetry. To test: start Milon from Start, select
> a word in any app (e.g. Edge or Notepad) and press Ctrl+F10, or hold Ctrl and right-click a word. The tray icon menu
> has Settings and How to use.

**Store listing (English):**

* **Short description:** Translate any word, in any app, with one click: translation, dictionary and synonyms in ~130 languages, plus a unit and currency converter.
* **Description:**

  > Milon is a free, open-source pop-up dictionary for Windows. Select a word or just point at it, press a shortcut,
  > and a small popup shows the translation, meanings and synonyms, right where you're reading.
  >
  > • Any two languages: choose your language and the one you translate into; text in ~130 languages is detected automatically.
  > • Dictionary and thesaurus: meanings by part of speech, back-translations, synonyms in both languages, and antonyms and definitions for English.
  > • Converter: click "$25", "100 €", "5 km" or "72°F" to convert currencies (daily rates) and all 13 Windows Calculator unit categories.
  > • Works in browsers, Office, PDF readers, chat apps and most other programs.
  > • Interface in 21 languages, with right-to-left support for Hebrew, Arabic and Urdu.
  > • Four popup styles, light and dark, following your Windows theme.
  > • Private: no account, no ads, no tracking.
  >
  > Shortcuts: Ctrl+F10 translates the selection, Ctrl+Right-click the word under the mouse; add Shift for the thesaurus.

* **Features list:** reuse the bullets above.
* **Screenshots:** the Store wants desktop screenshots of at least 1366 × 768. Take 3–5 with the popup over a real app
  (browser article, Word document, converter on a price), in light and dark.
* **Other languages:** Milon's UI speaks 21 languages, so add listings for the biggest markets first (Spanish,
  Portuguese, French, German, Arabic, Russian, Japanese, Chinese, Hindi, Hebrew). Machine-translate the text above and
  ask a native speaker to check it when you can.

**After approval:** set `storeProductId` in `site/index.html` to the product ID (e.g. `9N...`) and update the Store
row in both READMEs with the link `https://apps.microsoft.com/detail/<product ID>`.

**Each release:** Partner Center → Milon → **Update** → Packages → upload the new bundle from the Release workflow's
`store-package` artifact → Submit.

## 4. Code signing with SignPath Foundation (once)

Free for open-source projects. The certificate is issued to *SignPath Foundation*, so Windows shows that name as the
publisher. Signing removes the "unknown publisher" warnings; SmartScreen reputation still builds up over the first
downloads.

The repository already meets the conditions: MIT license, no proprietary code, released and documented, the
**Code signing policy** section in the README, team roles in CONTRIBUTING, a privacy policy shown during setup, CI builds
from source, and uninstall support.

1. Apply at <https://signpath.org/apply> with the repository URL and the website.
2. After approval, in SignPath:
   * Create the project **Milon** and connect GitHub as a trusted build system for `elSagie/Milon`.
   * Add an artifact configuration with slug **msi** and paste `.signpath/artifact-configuration.xml`
     (adjust the metadata restrictions if SignPath asks for others).
   * Create a signing policy with slug **release-signing**, with yourself as approver.
   * Create a CI user and copy its API token.
3. In GitHub → Settings → Secrets and variables → Actions:
   * Variable `SIGNPATH_ORGANIZATION_ID` = your SignPath organization ID.
   * Secret `SIGNPATH_API_TOKEN` = the CI user's token.
   * (Only if you used other slugs: variables `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_POLICY_SLUG`, `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG`.)
4. Re-run the Release workflow for the current tag (Actions → Release → Run workflow → `v2.2.2`). Approve the request in
   SignPath within 4 hours; the signed MSIs replace the unsigned ones on the release.
5. Change the first paragraph of **Code signing policy** in both READMEs to:
   *Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).*
   and update the SmartScreen notes in the READMEs and on the website.

If the application is declined, the cheapest paid fallback is an open-source code signing certificate from Certum
(a smart-card or cloud certificate in your own name).

## 5. winget (once, then automatic)

1. After the release is published, get the exact released files and write the manifest:

   ```powershell
   gh release download v2.2.2 -p "*.msi" -D dist --clobber
   ./packaging/New-WingetManifest.ps1
   winget validate --manifest dist\winget\manifests\e\EliSagie\Milon\2.2.2
   ```

2. Submit it with [wingetcreate](https://github.com/microsoft/winget-create) (it forks microsoft/winget-pkgs and opens
   the pull request):

   ```powershell
   winget install Microsoft.WingetCreate
   wingetcreate submit --token <classic GitHub token with public_repo> dist\winget\manifests\e\EliSagie\Milon\2.2.2
   ```

3. When the pull request is merged, add the repository variable `WINGET_PACKAGE_PUBLISHED` = `true` and the secret
   `WINGET_TOKEN` (the same kind of token). From then on, publishing a GitHub release submits the update automatically.

## 6. Promotion

### Assets to prepare first

* **Demo clip** (30–60 s, no sound needed): point at a word in a browser → popup; select a sentence → translation;
  click a price → converter; switch to a third language. Record with the Snipping Tool or Clipchamp; export an MP4
  and a GIF under 10 MB for READMEs and posts.
* **3–5 screenshots** at 1920 × 1080 (popup over a real page), light and dark.
* **One-liner:** *Milon – translate any word, in any app, with one click. Free and open source for Windows.*

### Phase 1: be findable

* Microsoft Store listing (step 3), website and winget (step 5).
* **AlternativeTo:** add Milon (<https://alternativeto.net/software/new/>) as an alternative to Babylon, QTranslate,
  Google Translate, DeepL, Lingoes and Translate Client. Tags: translator, dictionary, thesaurus, popup, free, open source.
* **Download sites:** submit to Softpedia, MajorGeeks, Neowin software, FileHorse and Uptodown (they link back and
  often review free tools). Mention there's no adware and link the source code.
* **Curated lists:** open pull requests to "awesome" Windows lists (for example
  <https://github.com/Awesome-Windows/Awesome>) under translation/productivity tools.
* GitHub topics and a good README are already in place.

### Phase 2: launch moment

Post on one day, be online to answer comments, and say you're the author everywhere.

* **Product Hunt:** schedule for a Tuesday–Thursday at 00:01 Pacific time.
  * Tagline: *Translate any word, in any app, with one click (free, open source)*
  * First comment:
    > Hi! I built Milon because I missed the old Babylon-style "click a word, get a translation" tools on Windows.
    > Select or point at a word, press Ctrl+F10 or Ctrl+Right-click, and a popup shows the translation, meanings and
    > synonyms in any of ~130 languages. It also converts prices and units. No ads, no account, MIT licensed.
    > I'd love feedback, especially from people whose language isn't English: the UI is in 21 languages and I'm
    > looking for native speakers to review them.
* **Hacker News (Show HN):**
  * Title: *Show HN: Milon – open-source click-to-translate popup for Windows (.NET 10/WPF)*
  * Text: what it does, why (Babylon nostalgia, no good free modern alternative), how it reads text in other apps
    (UI Automation → Ctrl+C fallback), language detection without a network call, link to GitHub.
* **Reddit** (read each subreddit's self-promotion rules first; post as a person, not an ad):
  r/windows, r/Windows11, r/software, r/opensource, r/languagelearning, r/dotnet and r/csharp (technical angle),
  and language-specific communities (r/Spanish, r/French, r/German, r/hebrew, r/LearnJapanese...).
  Title idea: *I made a free, open-source "point at any word to translate it" app for Windows (130 languages)*.
* **Article:** a "how I built it" post on dev.to or Medium (reading text under the cursor with UI Automation,
  script-based language detection, drawing the icon in code, single-file .NET 10 + MSIX), linking the repo.
* **LinkedIn / X / Mastodon:** the demo clip, the one-liner and the website link.
* **Hebrew audience:** Facebook groups for olim and English learners, Geektime and tech WhatsApp groups. "תחליף
  חינמי לבבילון" is a strong hook in Israel.

### Phase 3: keep growing

* **Language communities:** language-learning forums and Discords, translator communities (ProZ), expat and
  immigrant groups, ESL teachers and university language departments. Offer the tool, not a pitch.
* **Native-speaker reviewers:** ask in each language's community for help reviewing the UI translation (issue form
  "UI translation correction"). Credit reviewers in the CHANGELOG; every reviewer becomes a promoter in their community.
* **Tech press and YouTubers:** a short e-mail to Windows-focused sites and channels (Windows Central, Neowin,
  gHacks, Windows tip channels) with the clip, the one-liner, "free, open source, no ads" and the website.
* **Store ratings:** ask happy users (in posts and the README) to rate Milon in the Store; ratings drive Store ranking.
* **Release notes as news:** every version gets a short post with a GIF of the new feature.

### Measuring

```powershell
# Installer downloads per release
gh api repos/elSagie/Milon/releases --jq '.[] | {tag: .tag_name, downloads: ([.assets[].download_count] | add)}'
```

* Partner Center → Analytics: Store acquisitions, installs, ratings and crashes.
* GitHub → Insights → Traffic: visitors and referrers (where people come from).
* Milon itself collects nothing, and that's part of the pitch: keep it that way.

## 7. Every release

1. Bump `<Version>` in `Milon.csproj`; update `CHANGELOG.md` and both READMEs.
2. If UI strings changed: `./i18n/Update-Strings.ps1 -Translate`, then review the Hebrew strings by hand.
3. Commit, push, tag `vX.Y`, push the tag.
4. Approve the signing request in SignPath; review and publish the draft release (winget updates itself).
5. Upload the `store-package` artifact to Partner Center.
6. Post the release notes (Phase 3).
