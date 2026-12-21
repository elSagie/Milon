<#
.SYNOPSIS
  Builds the Microsoft Store package: dist\Milon-<version>.msixbundle (or dist\Milon-<version>-<arch>.msix)

.DESCRIPTION
  1. Publishes the Store build of Milon (-p:MilonStore=true: startup task API, Store-managed updates) per runtime,
     self-contained, as a folder (MSIX compresses it; no single-file extraction at startup).
  2. Runs the offline self-test against it when this PC can run that architecture.
  3. Draws the logos (Milon.exe --export-logos) and indexes them into resources.pri with makepri.
  4. Fills in packaging\AppxManifest.xml from packaging\store-identity.json and packs each runtime with makeappx;
     several runtimes are combined into one .msixbundle, which is what you upload to Partner Center.

  The Store signs the package itself, so the upload needs no certificate. To install a package locally first, sign it
  with a test certificate whose subject equals the Publisher in store-identity.json (-CertificateThumbprint) and
  trust that certificate (see docs\launch-playbook.md). Never commit certificates or their passwords.

  makeappx, makepri and signtool come from the Microsoft.Windows.SDK.BuildTools NuGet package, restored through
  your NuGet feeds; no Windows SDK installation is needed.

.EXAMPLE
  ./packaging/build-msix.ps1                                    # x64 + arm64 bundle for the Store
  ./packaging/build-msix.ps1 -Runtime win-x64 -CertificateThumbprint 0123ABCD...   # signed local test package
#>
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string[]]$Runtime = @('win-x64', 'win-arm64'),
    [string]$IdentityFile = (Join-Path $PSScriptRoot 'store-identity.json'),
    # Thumbprint of a code-signing certificate in Cert:\CurrentUser\My, for local test installs only.
    [string]$CertificateThumbprint,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root

$buildToolsVersion = '10.0.28000.3231'
$project = Join-Path $root 'Milon.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Could not read <Version> from Milon.csproj.' }
# The Store wants Major.Minor.Build.0 (the fourth part is reserved and must be 0).
$parts = @($version.Split('.'))
while ($parts.Count -lt 3) { $parts += '0' }
$packageVersion = (($parts | Select-Object -First 3) + '0') -join '.'

$identity = Get-Content -LiteralPath $IdentityFile -Raw | ConvertFrom-Json
foreach ($name in 'IdentityName', 'Publisher', 'PublisherDisplayName') {
    if ([string]::IsNullOrWhiteSpace($identity.$name)) { throw "$name is missing in $IdentityFile." }
}

$work = Join-Path $root 'obj\msix'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $work, $dist -Force | Out-Null

function Get-BuildTool([string]$name) {
    $packages = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
    $toolDir = Join-Path $packages.Trim() "microsoft.windows.sdk.buildtools\$buildToolsVersion\bin"
    if (-not (Test-Path -LiteralPath $toolDir)) {
        Write-Host "Restoring Microsoft.Windows.SDK.BuildTools $buildToolsVersion..."
        $toolsProject = Join-Path $work 'tools\tools.csproj'
        New-Item -ItemType Directory -Path (Split-Path $toolsProject) -Force | Out-Null
        Set-Content -LiteralPath $toolsProject -Encoding UTF8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageDownload Include="Microsoft.Windows.SDK.BuildTools" Version="[$buildToolsVersion]" /></ItemGroup>
</Project>
"@
        dotnet restore $toolsProject -nologo | Out-Host
        if ($LASTEXITCODE -ne 0) { throw 'Restoring Microsoft.Windows.SDK.BuildTools failed.' }
    }

    $hostDir = if ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') { 'arm64' } else { 'x64' }
    $tool = Get-ChildItem -LiteralPath $toolDir -Recurse -Filter $name | Where-Object { $_.Directory.Name -eq $hostDir } | Select-Object -First 1
    if (-not $tool) { throw "$name was not found in $toolDir." }
    return $tool.FullName
}

function Invoke-Tool([string]$tool, [string[]]$arguments) {
    # These tools list every file they touch; show their output only when they fail.
    $output = & $tool @arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        $output | Out-Host
        throw "$(Split-Path $tool -Leaf) failed (exit code $LASTEXITCODE)."
    }
}

$makeAppx = Get-BuildTool 'makeappx.exe'
$makePri = Get-BuildTool 'makepri.exe'

Write-Host "`n== Drawing the logos =="
$resources = Join-Path $work 'resources'
if (Test-Path -LiteralPath $resources) { Remove-Item -LiteralPath $resources -Recurse -Force }
$images = Join-Path $resources 'Images'
dotnet run --project $project -c Release -- --export-logos $images
if ($LASTEXITCODE -ne 0 -or -not (Get-ChildItem -LiteralPath $images -Filter *.png)) { throw 'Exporting the logos failed.' }

# resources.pri maps Images\Square44x44Logo.png to the scale and target-size variants; only the images are indexed.
# Without <packaging>, every scale stays in the one resources.pri (split .pri files only work in resource packs).
$priConfig = Join-Path $work 'priconfig.xml'
Invoke-Tool $makePri @('createconfig', '/cf', $priConfig, '/dq', 'en-US', '/pv', '10.0.0', '/o')
$config = [xml](Get-Content -LiteralPath $priConfig -Raw)
$packaging = $config.resources.SelectSingleNode('packaging')
if ($packaging) { [void]$config.resources.RemoveChild($packaging) }
$config.Save($priConfig)

$hostArch = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture
$packagesDir = Join-Path $work 'packages'
if (Test-Path -LiteralPath $packagesDir) { Remove-Item -LiteralPath $packagesDir -Recurse -Force }
New-Item -ItemType Directory -Path $packagesDir | Out-Null

foreach ($rid in $Runtime) {
    $arch = $rid.Substring('win-'.Length)
    Write-Host "`n== Publishing the Store build for $arch =="
    $layout = Join-Path $work "layout\$arch"
    if (Test-Path -LiteralPath $layout) { Remove-Item -LiteralPath $layout -Recurse -Force }
    dotnet publish $project -c Release -r $rid --self-contained true -o $layout -nologo `
        -p:MilonStore=true -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    $canRun = $arch -eq 'x64' -or $hostArch -eq [System.Runtime.InteropServices.Architecture]::Arm64
    if (-not $SkipTests -and $canRun) {
        Write-Host "`n== Self-test (offline, Store build, $arch) =="
        $test = Start-Process -FilePath (Join-Path $layout 'Milon.exe') -ArgumentList '--selftest', '--offline' -Wait -PassThru -NoNewWindow
        $log = Join-Path $env:APPDATA 'Milon\selftest.log'
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Encoding UTF8 | Select-Object -Last 3 }
        if ($test.ExitCode -ne 0) { throw "Self-test failed (exit code $($test.ExitCode)). Full log: $log" }
    }

    Copy-Item -LiteralPath $images -Destination $layout -Recurse
    $manifest = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw -Encoding UTF8).
        Replace('$IdentityName$', [Security.SecurityElement]::Escape($identity.IdentityName)).
        Replace('$Publisher$', [Security.SecurityElement]::Escape($identity.Publisher)).
        Replace('$PublisherDisplayName$', [Security.SecurityElement]::Escape($identity.PublisherDisplayName)).
        Replace('$Version$', $packageVersion).
        Replace('$Architecture$', $arch)
    $manifestPath = Join-Path $layout 'AppxManifest.xml'
    [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))

    Copy-Item -LiteralPath $manifestPath -Destination $resources -Force
    Invoke-Tool $makePri @('new', '/pr', $resources, '/cf', $priConfig, '/mn', (Join-Path $resources 'AppxManifest.xml'),
        '/of', (Join-Path $layout 'resources.pri'), '/o')

    Write-Host "`n== Packing the $arch MSIX =="
    $msix = Join-Path $packagesDir "Milon-$version-$arch.msix"
    Invoke-Tool $makeAppx @('pack', '/d', $layout, '/p', $msix, '/o')
}

$outputs = @(Get-ChildItem -LiteralPath $packagesDir -Filter *.msix)
Get-ChildItem -LiteralPath $dist -Filter 'Milon-*.msix*' | Remove-Item -Force
if ($outputs.Count -gt 1) {
    Write-Host "`n== Bundling =="
    $target = Join-Path $dist "Milon-$version.msixbundle"
    Invoke-Tool $makeAppx @('bundle', '/d', $packagesDir, '/p', $target, '/bv', $packageVersion, '/o')
}
else {
    $target = Join-Path $dist $outputs[0].Name
    Copy-Item -LiteralPath $outputs[0].FullName -Destination $target -Force
}

if ($CertificateThumbprint) {
    Write-Host "`n== Signing with the test certificate $CertificateThumbprint =="
    $signTool = Get-BuildTool 'signtool.exe'
    Invoke-Tool $signTool @('sign', '/fd', 'SHA256', '/sha1', $CertificateThumbprint, '/s', 'My', $target)
}

$sizeMb = [math]::Round((Get-Item -LiteralPath $target).Length / 1MB, 1)
Write-Host "`nStore package: $target ($sizeMb MB, version $packageVersion)"
if (-not $CertificateThumbprint) { Write-Host 'Unsigned: upload it to Partner Center, which signs it. Sign it with -CertificateThumbprint to install it locally.' }
