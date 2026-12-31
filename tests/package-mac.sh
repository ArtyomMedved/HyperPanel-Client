#!/bin/bash
# Run after cargo build --locked --release on Apple Silicon.
set -euo pipefail
cd "$(dirname "$0")/.."

version=$(plutil -extract version raw tauri.conf.json)
identifier=$(plutil -extract identifier raw tauri.conf.json)
product=$(plutil -extract productName raw tauri.conf.json)
binary=hyperpanel-desktop
source="${CARGO_TARGET_DIR:-target}/release/$binary"
[[ "$product" == HyperPanel && "$version" == 0.3.0-beta.3 ]]
grep -Fxq "version = \"$version\"" Cargo.toml
if [[ ! -x "$source" || "$(lipo -archs "$source")" != arm64 ]]; then
    echo "Expected an arm64 release executable at $source" >&2
    exit 1
fi

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
app="$stage/$product.app"
contents="$app/Contents"
mkdir -p "$contents/MacOS" "$contents/Resources"
# Tauri embeds the launcher and the Rust binary includes the Ruby helper.
install -m 755 "$source" "$contents/MacOS/$binary"
install -m 644 icons/icon.icns THIRD-PARTY.txt "$contents/Resources/"
plist="$contents/Info.plist"
plutil -create xml1 "$plist"
plutil -insert CFBundleIdentifier -string "$identifier" "$plist"
plutil -insert CFBundleName -string "$product" "$plist"
plutil -insert CFBundleDisplayName -string "$product" "$plist"
plutil -insert CFBundleExecutable -string "$binary" "$plist"
plutil -insert CFBundlePackageType -string APPL "$plist"
plutil -insert CFBundleIconFile -string icon.icns "$plist"
plutil -insert CFBundleInfoDictionaryVersion -string 6.0 "$plist"
plutil -insert CFBundleShortVersionString -string "$version" "$plist"
plutil -insert CFBundleVersion -string "$version" "$plist"
plutil -insert NSHighResolutionCapable -bool YES "$plist"
plutil -lint "$plist"
codesign --force --sign - "$app"

archive="HyperPanel-Client-$version-macOS-arm64.zip"
ditto -c -k --norsrc --noextattr --keepParent "$app" "$stage/$archive"
ditto -x -k "$stage/$archive" "$stage/check"
copy="$stage/check/$product.app"
codesign --verify --deep --strict "$copy"
[[ -x "$copy/Contents/MacOS/$binary" ]]
cmp "$contents/MacOS/$binary" "$copy/Contents/MacOS/$binary"
cmp "$plist" "$copy/Contents/Info.plist"
cmp icons/icon.icns "$copy/Contents/Resources/icon.icns"
cmp THIRD-PARTY.txt "$copy/Contents/Resources/THIRD-PARTY.txt"

mkdir -p dist
mv "$stage/$archive" dist/
cd dist
shasum -a 256 "$archive" > "$archive.sha256"
shasum -a 256 -c "$archive.sha256"
