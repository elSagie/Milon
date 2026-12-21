# Security policy

## Supported versions

Only the latest release of Milon gets fixes. Milon tells you when a new version is available (Microsoft Store
installs update automatically).

## Reporting a vulnerability

Please **don't open a public issue** for security problems. Report them privately through
[GitHub's private vulnerability reporting](https://github.com/elSagie/Milon/security/advisories/new).

Include the Milon version, your Windows version and the steps to reproduce. You'll get a reply within a week, and
fixed issues are credited in the CHANGELOG unless you prefer otherwise.

## Verifying a download

* Download Milon only from the [Microsoft Store](https://elsagie.github.io/Milon/#download), winget
  (`EliSagie.Milon`) or this repository's [Releases](https://github.com/elSagie/Milon/releases) page.
* Each release lists SHA256 checksums in `SHA256SUMS.txt`. Compare with `Get-FileHash .\Milon-<version>-x64.msi`.
* Installers are built from this repository by GitHub Actions ([release workflow](.github/workflows/release.yml)).
