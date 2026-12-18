#!/usr/bin/env bash
# Builds a portable, self-contained single-file build for Windows or Linux into dist/.
#   RID=linux-x64 scripts/package-portable.sh     # -> dist/DW2SaveEditor-<version>-linux-x64.tar.gz
#   RID=win-x64   scripts/package-portable.sh     # -> dist/DW2SaveEditor-<version>-win-x64.zip
#   VERSION=0.2.0 RID=win-x64 scripts/package-portable.sh
# Works from any OS that has the .NET SDK (cross-publishing needs no Windows machine).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
RID="${RID:-linux-x64}"
VERSION="${VERSION:-0.1.0}"
NAME="DW2SaveEditor-$VERSION-$RID"

DIST="$ROOT/dist"
STAGE="$DIST/$NAME"

echo "==> Publishing $RID (self-contained, single file)"
rm -rf "$STAGE"
dotnet publish "$ROOT/src/DW2SaveEditor/DW2SaveEditor.fsproj" \
  -c Release -r "$RID" --self-contained true \
  -p:Version="$VERSION" \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none \
  -o "$STAGE" --nologo -v quiet

# Native debug symbols and XML docs are not needed to run the app.
rm -f "$STAGE"/*.pdb "$STAGE"/*.xml
cp "$ROOT/LICENSE" "$STAGE/"

echo "==> Archiving"
case "$RID" in
  win-*)
    ARCHIVE="$DIST/$NAME.zip"
    rm -f "$ARCHIVE"
    (cd "$STAGE" && zip -qr "$ARCHIVE" .)
    ;;
  *)
    cp "$ROOT/assets/AppIcon.png" "$STAGE/"
    chmod +x "$STAGE/DW2SaveEditor"
    ARCHIVE="$DIST/$NAME.tar.gz"
    tar -czf "$ARCHIVE" -C "$DIST" "$NAME"
    ;;
esac

rm -rf "$STAGE"
echo "==> Done: $ARCHIVE ($(du -h "$ARCHIVE" | cut -f1))"
