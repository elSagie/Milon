#!/usr/bin/env bash
# Builds Milon for macOS on a Mac: runs the core tests, builds the universal Milon.app (Apple silicon + Intel),
# signs it and packs dist/Milon-<version>-mac.dmg.
#
# Needs: macOS with Xcode, the .NET 10 SDK and the workload (dotnet workload install macos).
#
# Signing (optional; without it the app is ad-hoc signed and Gatekeeper warns on other Macs):
#   MILON_SIGN_IDENTITY   "Developer ID Application: Your Name (TEAMID)", from the login keychain
#   MILON_NOTARY_PROFILE  a notarytool keychain profile (xcrun notarytool store-credentials), to notarize and staple
# Extra MSBuild arguments can be passed in MILON_MSBUILD_ARGS, e.g. "-p:ValidateXcodeVersion=false -p:Registrar=dynamic"
# when the installed Xcode is older than the one the macOS workload expects (error MT0179).
set -euo pipefail

cd "$(dirname "$0")"
root="$(cd .. && pwd)"
configuration=Release
version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$root/Milon.csproj" | head -1)"
dist="$root/dist"

echo "== Milon $version for macOS"

echo "== Core tests"
dotnet run --project Milon.Core.Tests -c "$configuration"

echo "== App icon"
icns="Milon.Mac/Resources/Milon.icns"
if [ ! -f "$icns" ]; then
  iconset="$(mktemp -d)/Milon.iconset"
  mkdir -p "$iconset" "$(dirname "$icns")"
  source_png="$root/design/Milon_Icon_Designer_Orange.png"
  for size in 16 32 128 256 512; do
    sips -z $size $size "$source_png" --out "$iconset/icon_${size}x${size}.png" > /dev/null
    sips -z $((size * 2)) $((size * 2)) "$source_png" --out "$iconset/icon_${size}x${size}@2x.png" > /dev/null
  done
  iconutil -c icns "$iconset" -o "$icns"
fi

echo "== Build"
# shellcheck disable=SC2086
dotnet build Milon.Mac -c "$configuration" ${MILON_MSBUILD_ARGS:-}
app="$(find Milon.Mac/bin/$configuration -maxdepth 3 -name Milon.app -type d | head -1)"
if [ -z "$app" ]; then
  echo "Milon.app was not found under Milon.Mac/bin/$configuration." >&2
  exit 1
fi

echo "== Sign"
if [ -n "${MILON_SIGN_IDENTITY:-}" ]; then
  codesign --force --deep --timestamp --options runtime --entitlements Milon.Mac/Entitlements.plist \
    --sign "$MILON_SIGN_IDENTITY" "$app"
else
  echo "MILON_SIGN_IDENTITY is not set: ad-hoc signing (fine on this Mac; other Macs will warn)."
  codesign --force --deep --options runtime --entitlements Milon.Mac/Entitlements.plist --sign - "$app"
fi
codesign --verify --deep --strict "$app"

echo "== Disk image"
mkdir -p "$dist"
dmg="$dist/Milon-$version-mac.dmg"
staging="$(mktemp -d)"
cp -R "$app" "$staging/"
ln -s /Applications "$staging/Applications"
rm -f "$dmg"
hdiutil create -volname "Milon $version" -srcfolder "$staging" -ov -format UDZO "$dmg" > /dev/null
rm -rf "$staging"

if [ -n "${MILON_SIGN_IDENTITY:-}" ]; then
  codesign --force --timestamp --sign "$MILON_SIGN_IDENTITY" "$dmg"
fi

if [ -n "${MILON_NOTARY_PROFILE:-}" ]; then
  echo "== Notarize"
  xcrun notarytool submit "$dmg" --keychain-profile "$MILON_NOTARY_PROFILE" --wait
  xcrun stapler staple "$dmg"
fi

(cd "$dist" && shasum -a 256 "$(basename "$dmg")")
echo "== Done: $dmg"
