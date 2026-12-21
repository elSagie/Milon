<#
.SYNOPSIS
  Builds the Milon installers: dist\Milon-<version>-x64.msi (and -arm64.msi)

.DESCRIPTION
  1. Creates assets\Milon.ico if it is missing (drawn by the app: Milon.exe --export-icon).
  2. Checks that the UI string tables (i18n\*.json) match the code (i18n\Update-Strings.ps1 -Check).
  3. Publishes Milon as one self-contained exe per runtime (no .NET install needed on the target PC).
  4. Runs the offline self-test against the published exe (skipped for ARM64 on a PC that can't run it).
  5. Builds the MSI with WiX Toolset v5 (downloaded automatically as a NuGet package).

.EXAMPLE
  ./build-installer.ps1                               # x64
  ./build-installer.ps1 -Runtime win-x64, win-arm64   # both
#>
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string[]]$Runtime = @('win-x64'),
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

$project = Join-Path $PSScriptRoot 'Milon.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Could not read <Version> from Milon.csproj.' }
# Releases are named Major.Minor (1.3); Windows Installer compares three-part versions (1.3.0) for upgrades.
$parts = @($version.Split('.'))
while ($parts.Count -lt 3) { $parts += '0' }
$msiVersion = ($parts | Select-Object -First 3) -join '.'

$icon = Join-Path $PSScriptRoot 'assets\Milon.ico'
if (-not (Test-Path -LiteralPath $icon)) {
    # The icon is drawn by IconFactory.cs, so the app itself writes the .ico file.
    Write-Host "`n== Creating $icon =="
    dotnet run --project $project -c Release -- --export-icon $icon
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $icon)) { throw 'Creating the app icon failed.' }
}

Write-Host "`n== Checking the UI string tables =="
$stringsScript = Join-Path $PSScriptRoot 'i18n\Update-Strings.ps1'
if ($PSVersionTable.PSVersion.Major -ge 7) {
    # Run in-process: the script only calls exit on failure, so start from a clean exit code.
    $global:LASTEXITCODE = 0
    & $stringsScript -Check
}
elseif (Get-Command pwsh -ErrorAction SilentlyContinue) {
    pwsh -NoProfile -ExecutionPolicy Bypass -File $stringsScript -Check
}
else {
    Write-Warning 'PowerShell 7 (pwsh) is not installed, so the UI string tables were not checked.'
    $global:LASTEXITCODE = 0
}
if ($LASTEXITCODE -ne 0) { throw 'The UI string tables are out of date. Run ./i18n/Update-Strings.ps1 -Translate.' }

$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$hostArch = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture

foreach ($rid in $Runtime) {
    $arch = $rid.Substring('win-'.Length)

    Write-Host "`n== Publishing Milon $version for $arch (self-contained, single file) =="
    $publishDir = Join-Path $PSScriptRoot "publish\$rid"
    if (Test-Path -LiteralPath $publishDir) { Remove-Item -LiteralPath $publishDir -Recurse -Force }
    dotnet publish $project -c Release -r $rid --self-contained true -o $publishDir -nologo `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    # The MSI installs exactly one file; anything else in the publish folder would be left out.
    $published = @(Get-ChildItem -LiteralPath $publishDir -File)
    if ($published.Count -ne 1 -or $published[0].Name -ne 'Milon.exe') {
        throw "Expected only Milon.exe in $publishDir, found: $($published.Name -join ', ')"
    }

    # x64 builds also run on ARM64 PCs (emulated); ARM64 builds only run on ARM64.
    $canRun = $arch -eq 'x64' -or $hostArch -eq [System.Runtime.InteropServices.Architecture]::Arm64
    if ($SkipTests) {
        Write-Host 'Self-test skipped (-SkipTests).'
    }
    elseif (-not $canRun) {
        Write-Host "Self-test skipped: this $hostArch PC can't run the $arch build."
    }
    else {
        Write-Host "`n== Self-test (offline, $arch) =="
        $exe = Join-Path $publishDir 'Milon.exe'
        $test = Start-Process -FilePath $exe -ArgumentList '--selftest', '--offline' -Wait -PassThru -NoNewWindow
        $log = Join-Path $env:APPDATA 'Milon\selftest.log'
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Encoding UTF8 | Select-Object -Last 8 }
        if ($test.ExitCode -ne 0) { throw "Self-test failed (exit code $($test.ExitCode)). Full log: $log" }
    }

    Write-Host "`n== Building the $arch MSI =="
    $wixOut = Join-Path $PSScriptRoot "obj\installer\$arch"
    if (Test-Path -LiteralPath $wixOut) { Remove-Item -LiteralPath $wixOut -Recurse -Force }
    dotnet build (Join-Path $PSScriptRoot 'installer\Milon.Installer.wixproj') -c Release -nologo `
        "-p:MilonVersion=$msiVersion" "-p:MilonFileVersion=$version" "-p:MilonPublishDir=$publishDir" `
        "-p:MilonArch=$arch"
    if ($LASTEXITCODE -ne 0) { throw "Building the $arch MSI failed." }

    $name = "Milon-$version-$arch.msi"
    $msi = Get-ChildItem -LiteralPath $wixOut -Filter $name -Recurse | Select-Object -First 1
    if (-not $msi) { throw "$name was not found under $wixOut." }

    # Replace older builds for this architecture; installers for other architectures stay.
    Get-ChildItem -LiteralPath $dist -Filter "Milon-*-$arch.msi" | Remove-Item -Force
    $target = Join-Path $dist $name
    Copy-Item -LiteralPath $msi.FullName -Destination $target -Force

    $sizeMb = [math]::Round((Get-Item -LiteralPath $target).Length / 1MB, 1)
    Write-Host "`nInstaller: $target ($sizeMb MB)"
}
