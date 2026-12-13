<#
.SYNOPSIS
  Builds the Milon installer: dist\Milon-<version>-x64.msi

.DESCRIPTION
  1. Creates assets\Milon.ico if it is missing.
  2. Publishes Milon as one self-contained exe (no .NET install needed on the target PC).
  3. Runs the offline self-test against the published exe.
  4. Builds the MSI with WiX Toolset v5 (downloaded automatically as a NuGet package).

.EXAMPLE
  ./build-installer.ps1
#>
param(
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

function New-MilonIcon([string]$Path) {
    Add-Type -AssemblyName System.Drawing
    $sizes = 16, 24, 32, 48, 64, 128, 256
    $frames = foreach ($size in $sizes) {
        $scale = $size / 32.0
        $bitmap = New-Object System.Drawing.Bitmap $size, $size
        $g = [System.Drawing.Graphics]::FromImage($bitmap)
        $g.SmoothingMode = 'AntiAlias'
        $g.TextRenderingHint = 'AntiAliasGridFit'
        $g.Clear([System.Drawing.Color]::Transparent)

        # Same design as IconFactory.cs: blue rounded square with a white "A" and "א".
        $d = [single](14 * $scale)
        $r = [single]($size - 1)
        $shape = New-Object System.Drawing.Drawing2D.GraphicsPath
        $shape.AddArc(0, 0, $d, $d, 180, 90)
        $shape.AddArc($r - $d, 0, $d, $d, 270, 90)
        $shape.AddArc($r - $d, $r - $d, $d, $d, 0, 90)
        $shape.AddArc(0, $r - $d, $d, $d, 90, 90)
        $shape.CloseFigure()
        $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0, 95, 184))
        $g.FillPath($blue, $shape)

        $font = New-Object System.Drawing.Font 'Segoe UI', ([single](15 * $scale)), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
        $format = New-Object System.Drawing.StringFormat
        $format.Alignment = 'Center'
        $format.LineAlignment = 'Center'
        $white = [System.Drawing.Brushes]::White
        $g.DrawString('A', $font, $white, (New-Object System.Drawing.RectangleF 0, ([single](1 * $scale)), ([single](17 * $scale)), ([single](30 * $scale))), $format)
        $g.DrawString([string][char]0x05D0, $font, $white, (New-Object System.Drawing.RectangleF ([single](14 * $scale)), ([single](1 * $scale)), ([single](17 * $scale)), ([single](30 * $scale))), $format)
        $g.Dispose()

        $png = New-Object System.IO.MemoryStream
        $bitmap.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
        $bitmap.Dispose()
        [pscustomobject]@{ Size = $size; Bytes = $png.ToArray() }
    }

    # ICO container with PNG-compressed frames (supported since Windows Vista).
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($frame in $frames) {
        $dimension = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) { $writer.Write($frame.Bytes) }
    $writer.Flush()

    New-Item -ItemType Directory -Force -Path (Split-Path $Path) | Out-Null
    [System.IO.File]::WriteAllBytes($Path, $stream.ToArray())
    Write-Host "Created $Path"
}

$icon = Join-Path $PSScriptRoot 'assets\Milon.ico'
if (-not (Test-Path -LiteralPath $icon)) { New-MilonIcon $icon }

Write-Host "`n== Publishing Milon $version (self-contained, single file) =="
$publishDir = Join-Path $PSScriptRoot 'publish'
if (Test-Path -LiteralPath $publishDir) { Remove-Item -LiteralPath $publishDir -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publishDir -nologo `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

# The MSI installs exactly one file; anything else in the publish folder would be left out.
$published = @(Get-ChildItem -LiteralPath $publishDir -File)
if ($published.Count -ne 1 -or $published[0].Name -ne 'Milon.exe') {
    throw "Expected only Milon.exe in $publishDir, found: $($published.Name -join ', ')"
}

if (-not $SkipTests) {
    Write-Host "`n== Self-test (offline) =="
    $exe = Join-Path $publishDir 'Milon.exe'
    $test = Start-Process -FilePath $exe -ArgumentList '--selftest', '--offline' -Wait -PassThru -NoNewWindow
    $log = Join-Path $env:APPDATA 'Milon\selftest.log'
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Encoding UTF8 | Select-Object -Last 8 }
    if ($test.ExitCode -ne 0) { throw "Self-test failed (exit code $($test.ExitCode)). Full log: $log" }
}

Write-Host "`n== Building the MSI =="
$dist = Join-Path $PSScriptRoot 'dist'
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
dotnet build (Join-Path $PSScriptRoot 'installer\Milon.Installer.wixproj') -c Release -nologo `
    "-p:MilonVersion=$msiVersion" "-p:MilonFileVersion=$version" "-p:MilonPublishDir=$publishDir"
if ($LASTEXITCODE -ne 0) { throw 'Building the MSI failed.' }

$msi = Get-ChildItem -LiteralPath $dist -Filter "Milon-$version-x64.msi" -Recurse | Select-Object -First 1
if (-not $msi) { throw "The MSI was not found under $dist." }
$target = Join-Path $dist $msi.Name
if ($msi.FullName -ne $target) { Move-Item -LiteralPath $msi.FullName -Destination $target -Force }
Get-ChildItem -LiteralPath $dist | Where-Object { $_.Name -ne $msi.Name } | Remove-Item -Recurse -Force

$sizeMb = [math]::Round((Get-Item -LiteralPath $target).Length / 1MB, 1)
Write-Host "`nInstaller: $target ($sizeMb MB)"
