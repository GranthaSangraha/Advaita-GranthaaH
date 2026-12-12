#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="$(tr -d '[:space:]' < "$ROOT_DIR/VERSION")"
# Optional override used by the local end-to-end update test, e.g.
#   VERSION_OVERRIDE=1.0.37 ./scripts/package_macos.sh --universal --dmg
[[ -n "${VERSION_OVERRIDE:-}" ]] && VERSION="$VERSION_OVERRIDE"

# App identity for the public/beta build.
APP_NAME="Advaita GranthaaH"
BUNDLE_ID="org.advaita.granthaah.desktop"
VERSION_DISPLAY="${VERSION}"

UNIVERSAL=false
CREATE_DMG=false
INSTALL_APP=false

for arg in "$@"; do
  case "$arg" in
    --universal) UNIVERSAL=true ;;
    --dmg)       CREATE_DMG=true ;;
    --install)   INSTALL_APP=true ;;
    *)
      echo "Unknown option: $arg" >&2
      echo "Usage: $0 [--universal] [--dmg] [--install]" >&2
      exit 1
      ;;
  esac
done

echo "Building ${APP_NAME} v${VERSION_DISPLAY} (universal=$UNIVERSAL)..."

if [ "$UNIVERSAL" = true ]; then
  swift build --package-path "$ROOT_DIR/macos-swift" -c release --arch arm64 --arch x86_64
  BIN_PATH=""
  for candidate in \
    "$ROOT_DIR/macos-swift/.build/apple/Products/Release/AdvaitaGranthaaH" \
    "$ROOT_DIR/macos-swift/.build/out/Products/Release/AdvaitaGranthaaH"; do
    if [ -f "$candidate" ]; then
      BIN_PATH="$candidate"
      break
    fi
  done
  if [ -z "$BIN_PATH" ]; then
    BIN_PATH="$(find "$ROOT_DIR/macos-swift/.build" -path '*Products/Release/AdvaitaGranthaaH' -type f | head -n 1)"
  fi
  if [ -z "$BIN_PATH" ]; then
    echo "Universal binary not found under macos-swift/.build" >&2
    exit 1
  fi
else
  swift build --package-path "$ROOT_DIR/macos-swift" -c release
  BIN_PATH="$ROOT_DIR/macos-swift/.build/release/AdvaitaGranthaaH"
fi

DIST_DIR="$ROOT_DIR/dist"
APP_DIR="$DIST_DIR/${APP_NAME}.app"

rm -rf "$APP_DIR"
mkdir -p "$APP_DIR/Contents/MacOS" "$APP_DIR/Contents/Resources"

cp "$BIN_PATH" "$APP_DIR/Contents/MacOS/${APP_NAME}"
cp "$ROOT_DIR/resources/corpus.sqlite" "$APP_DIR/Contents/Resources/corpus.sqlite"
cp "$ROOT_DIR/resources/AppIcon.icns" "$APP_DIR/Contents/Resources/AppIcon.icns"
# The scripture's bundled face: four weights of Noto Serif Devanagari, read from
# Contents/Resources/Fonts because Info.plist names that path below.
rm -rf "$APP_DIR/Contents/Resources/Fonts"
mkdir -p "$APP_DIR/Contents/Resources/Fonts"
cp "$ROOT_DIR"/resources/fonts/NotoSerifDevanagari-*.ttf "$APP_DIR/Contents/Resources/Fonts/"
cp "$ROOT_DIR/resources/fonts/OFL.txt" "$APP_DIR/Contents/Resources/Fonts/OFL.txt"

cat > "$APP_DIR/Contents/Info.plist" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>
  <string>${APP_NAME}</string>
  <key>CFBundleDisplayName</key>
  <string>${APP_NAME}</string>
  <key>CFBundleIdentifier</key>
  <string>${BUNDLE_ID}</string>
  <key>CFBundleExecutable</key>
  <string>${APP_NAME}</string>
  <key>CFBundleIconFile</key>
  <string>AppIcon</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleVersion</key>
  <string>$VERSION</string>
  <key>CFBundleShortVersionString</key>
  <string>${VERSION_DISPLAY}</string>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>ATSApplicationFontsPath</key>
  <string>Fonts</string>
</dict>
</plist>
EOF

codesign --force --deep --sign - "$APP_DIR"
echo "Packaged: $APP_DIR (v$VERSION_DISPLAY)"

if [ "$INSTALL_APP" = true ]; then
  pkill -x "$APP_NAME" 2>/dev/null || true
  rm -rf "/Applications/${APP_NAME}.app"
  cp -R "$APP_DIR" "/Applications/${APP_NAME}.app"
  echo "Installed: /Applications/${APP_NAME}.app (v$VERSION_DISPLAY)"
fi

if [ "$CREATE_DMG" = true ]; then
  if [ "$UNIVERSAL" = true ]; then
    ARCH_LABEL="universal"
  else
    ARCH_LABEL="$(uname -m)"
  fi
  DMG_NAME="Advaita.GranthaaH_${VERSION_DISPLAY}_${ARCH_LABEL}.dmg"
  DMG_PATH="$DIST_DIR/$DMG_NAME"
  DMG_STAGE="$DIST_DIR/dmg-staging"

  rm -rf "$DMG_STAGE" "$DMG_PATH"
  mkdir -p "$DMG_STAGE"
  cp -R "$APP_DIR" "$DMG_STAGE/"
  ln -s /Applications "$DMG_STAGE/Applications"

  hdiutil create -volname "$APP_NAME" -srcfolder "$DMG_STAGE" -ov -format UDZO "$DMG_PATH"
  rm -rf "$DMG_STAGE"
  echo "Created DMG: $DMG_PATH"
fi
