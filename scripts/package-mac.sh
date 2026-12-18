#!/usr/bin/env bash
# Builds "DW2 Save Editor.app" into dist/.
#   scripts/package-mac.sh                  # Apple Silicon (osx-arm64)
#   RID=osx-x64 scripts/package-mac.sh      # Intel Macs
#   VERSION=0.2.0 scripts/package-mac.sh
# Also writes dist/DW2SaveEditor-<version>-<rid>.zip, the file attached to GitHub releases.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
RID="${RID:-osx-arm64}"
VERSION="${VERSION:-0.1.0}"
APP_NAME="DW2 Save Editor"
BUNDLE_ID="${BUNDLE_ID:-io.github.aldirafa.DW2SaveEditor}"
EXECUTABLE="DW2SaveEditor"

DIST="$ROOT/dist"
PUBLISH="$DIST/publish-$RID"
APP="$DIST/$APP_NAME.app"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

echo "==> Publishing $RID (self-contained)"
rm -rf "$PUBLISH" "$APP"
dotnet publish "$ROOT/src/DW2SaveEditor/DW2SaveEditor.fsproj" \
  -c Release -r "$RID" --self-contained true \
  -p:Version="$VERSION" \
  -o "$PUBLISH" --nologo -v quiet

echo "==> Assembling $APP_NAME.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"

ICONSET="$WORK/AppIcon.iconset"
mkdir -p "$ICONSET"
for size in 16 32 128 256 512; do
  sips -z "$size" "$size" "$ROOT/assets/AppIcon.png" --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
  double=$((size * 2))
  sips -z "$double" "$double" "$ROOT/assets/AppIcon.png" --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>                <string>$APP_NAME</string>
  <key>CFBundleDisplayName</key>         <string>$APP_NAME</string>
  <key>CFBundleIdentifier</key>          <string>$BUNDLE_ID</string>
  <key>CFBundleVersion</key>             <string>$VERSION</string>
  <key>CFBundleShortVersionString</key>  <string>$VERSION</string>
  <key>CFBundleExecutable</key>          <string>$EXECUTABLE</string>
  <key>CFBundleIconFile</key>            <string>AppIcon</string>
  <key>CFBundlePackageType</key>         <string>APPL</string>
  <key>CFBundleInfoDictionaryVersion</key><string>6.0</string>
  <key>LSApplicationCategoryType</key>   <string>public.app-category.utilities</string>
  <key>LSMinimumSystemVersion</key>      <string>12.0</string>
  <key>NSHighResolutionCapable</key>     <true/>
</dict>
</plist>
PLIST

echo "==> Ad-hoc signing"
# Not a Developer ID signature: enough to run on this Mac, not to pass Gatekeeper elsewhere.
codesign --force --deep --sign - "$APP"

rm -rf "$PUBLISH"

echo "==> Zipping"
# ditto keeps the bundle's symlinks, permissions and signature intact.
ZIP="$DIST/DW2SaveEditor-$VERSION-$RID.zip"
rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"

echo "==> Done: $APP ($(du -sh "$APP" | cut -f1)), $ZIP ($(du -h "$ZIP" | cut -f1))"
