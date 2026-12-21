<#
.SYNOPSIS
  Writes the winget manifest for a Milon release: dist\winget\manifests\e\EliSagie\Milon\<version>\*.yaml

.DESCRIPTION
  Reads the ProductCode and SHA256 of the MSIs in dist\ (build them with build-installer.ps1 -Runtime win-x64, win-arm64)
  and points the installer URLs at the GitHub release, so run it with the same files you upload to the release.
  For the first submission, copy the folder into a fork of https://github.com/microsoft/winget-pkgs, check it with
  "winget validate --manifest <folder>" and open a pull request (see docs\launch-playbook.md). Later versions are
  submitted by .github\workflows\winget.yml when a release is published.

.EXAMPLE
  ./packaging/New-WingetManifest.ps1
#>
param(
    [string]$Version,
    [string]$Repository = 'elSagie/Milon',
    [string]$PackageIdentifier = 'EliSagie.Milon'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Version) {
    $Version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Milon.csproj') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}

function Get-MsiProperty([string]$path, [string]$property) {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $database = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, @($path, 0))
    $view = $database.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $database, @("SELECT Value FROM Property WHERE Property='$property'"))
    $view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null) | Out-Null
    $record = $view.GetType().InvokeMember('Fetch', 'InvokeMethod', $null, $view, $null)
    $value = $record.GetType().InvokeMember('StringData', 'GetProperty', $null, $record, @(1))
    $view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null) | Out-Null
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($database) | Out-Null
    return $value
}

$installers = foreach ($arch in 'x64', 'arm64') {
    $name = "Milon-$Version-$arch.msi"
    $msi = Join-Path $root "dist\$name"
    if (-not (Test-Path -LiteralPath $msi)) { throw "$msi is missing. Run ./build-installer.ps1 -Runtime win-x64, win-arm64 first." }
    [pscustomobject]@{
        Architecture = $arch
        Url          = "https://github.com/$Repository/releases/download/v$Version/$name"
        Sha256       = (Get-FileHash -LiteralPath $msi -Algorithm SHA256).Hash
        ProductCode  = Get-MsiProperty $msi 'ProductCode'
        UpgradeCode  = Get-MsiProperty $msi 'UpgradeCode'
        # Installed apps shows the MSI's three-part ProductVersion (2.2.0), which winget matches against.
        DisplayVersion = Get-MsiProperty $msi 'ProductVersion'
    }
}

$publisher, $package = $PackageIdentifier.Split('.', 2)
$folder = Join-Path $root "dist\winget\manifests\$($publisher.Substring(0, 1).ToLowerInvariant())\$publisher\$package\$Version"
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$schema = '1.9.0'
$utf8 = [System.Text.UTF8Encoding]::new($false)

function Write-Manifest([string]$file, [string]$type, [string]$body) {
    $text = "# yaml-language-server: `$schema=https://aka.ms/winget-manifest.$type.$schema.schema.json`n`n$($body.Trim())`nManifestVersion: $schema`n"
    [System.IO.File]::WriteAllText((Join-Path $folder $file), $text.Replace("`r`n", "`n"), $utf8)
}

Write-Manifest "$PackageIdentifier.yaml" 'version' @"
PackageIdentifier: $PackageIdentifier
PackageVersion: '$Version'
DefaultLocale: en-US
ManifestType: version
"@

$installerEntries = ($installers | ForEach-Object {
@"
- Architecture: $($_.Architecture)
  InstallerUrl: $($_.Url)
  InstallerSha256: $($_.Sha256)
  ProductCode: '$($_.ProductCode)'
  AppsAndFeaturesEntries:
  - DisplayName: Milon
    Publisher: Eli Sagie
    DisplayVersion: '$($_.DisplayVersion)'
    ProductCode: '$($_.ProductCode)'
    UpgradeCode: '$($_.UpgradeCode)'
"@
}) -join "`n"

Write-Manifest "$PackageIdentifier.installer.yaml" 'installer' @"
PackageIdentifier: $PackageIdentifier
PackageVersion: '$Version'
MinimumOSVersion: 10.0.17763.0
InstallerType: msi
Scope: user
InstallModes:
- interactive
- silent
- silentWithProgress
UpgradeBehavior: install
ReleaseDate: $(Get-Date -Format 'yyyy-MM-dd')
Installers:
$installerEntries
ManifestType: installer
"@

Write-Manifest "$PackageIdentifier.locale.en-US.yaml" 'defaultLocale' @"
PackageIdentifier: $PackageIdentifier
PackageVersion: '$Version'
PackageLocale: en-US
Publisher: Eli Sagie
PublisherUrl: https://github.com/elSagie
PublisherSupportUrl: https://github.com/$Repository/issues
PrivacyUrl: https://github.com/$Repository/blob/main/PRIVACY.md
Author: Eli Sagie
PackageName: Milon
PackageUrl: https://elsagie.github.io/Milon/
License: MIT
LicenseUrl: https://github.com/$Repository/blob/main/LICENSE
Copyright: Copyright (c) 2026 Eli Sagie
ShortDescription: On-click translator for any language, thesaurus and unit/currency converter.
Description: |-
  Milon is a free, open-source tray app in the spirit of Babylon. Select a word or point at it and press a shortcut
  (Ctrl+F10 or Ctrl+Right-click) to translate it between any two of ~130 languages, see dictionary meanings and
  synonyms, or convert prices and measurements like Windows Calculator. Its UI is available in 21 languages.
Moniker: milon
Tags:
- translator
- translation
- dictionary
- thesaurus
- synonyms
- converter
- currency
- units
- language
- hebrew
- babylon
- tray
- open-source
ReleaseNotesUrl: https://github.com/$Repository/releases/tag/v$Version
ManifestType: defaultLocale
"@

Write-Host "winget manifest: $folder"
Get-ChildItem -LiteralPath $folder | ForEach-Object { Write-Host "  $($_.Name)" }
