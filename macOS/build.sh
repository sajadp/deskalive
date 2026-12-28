#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
dest="$(mktemp -d "$PWD/preview.XXXXXX")"
app="$dest/DeskAlive.app"
bundle="$app/Contents"
mkdir -p "$bundle/MacOS" "$bundle/Resources/Art"
cp macOS/Info.plist "$bundle/"
plutil -lint "$bundle/Info.plist"
test -s mac-art/world25.jpg
cp mac-art/*.jpg mac-art/*.png models/{10,13,14,15,17,20}.bin "$bundle/Resources/Art/"
cp COPYRIGHT.md "$bundle/Resources/"
xcrun clang++ -std=c++17 -O2 -Wall -Wextra -UNDEBUG macOS/CheckRig.cpp -o "$dest/CheckRig"
"$dest/CheckRig"
for arch in arm64 x86_64; do
    xcrun clang++ -std=c++17 -O2 -Wall -Wextra -fno-exceptions -fno-rtti \
        -target "$arch-apple-macosx13.0" -c macOS/CursorBridge.cpp -o "$dest/pet-$arch.o"
    xcrun clang++ -std=c++17 -O2 -Wall -Wextra -fno-exceptions -fno-rtti \
        -target "$arch-apple-macosx13.0" -c macOS/WindowKitten.cpp -o "$dest/kitten-$arch.o"
    xcrun swiftc -swift-version 5 -O -whole-module-optimization \
        -target "$arch-apple-macosx13.0" macOS/*.swift \
        -import-objc-header macOS/CursorBridge.h "$dest/pet-$arch.o" "$dest/kitten-$arch.o" -lc++ -framework CoreGraphics \
        -framework ScreenCaptureKit -framework AVFoundation -framework CoreMedia -framework AppKit -framework SwiftUI -framework IOKit -framework ServiceManagement \
        -framework QuartzCore -framework ImageIO -framework CoreImage -o "$dest/$arch"
done
xcrun lipo -create "$dest/arm64" "$dest/x86_64" -output "$bundle/MacOS/DeskAlive"
xcrun lipo "$bundle/MacOS/DeskAlive" -verify_arch arm64 x86_64
xcrun lipo -archs "$bundle/MacOS/DeskAlive"
mkdir -p "$dest/DeskAlive.iconset"
for dim in 16 32 128 256 512; do
    for scale in 1 2; do
        side=$((dim*scale))
        tail=""
        if [[ $scale == 2 ]]; then tail="@2x"; fi
        sips -s format png -z "$side" "$side" mac-art/logo.png \
            --out "$dest/DeskAlive.iconset/icon_$(printf '%sx%s' "$dim" "$dim")$tail.png" >/dev/null
    done
done
iconutil -c icns -o "$bundle/Resources/DeskAlive.icns" "$dest/DeskAlive.iconset"
codesign --force --sign - "$app"
codesign --verify --strict --verbose=2 "$app"
"$bundle/MacOS/DeskAlive" --self-test
"$bundle/MacOS/DeskAlive" --smoke-test
mkdir -p MacPreview
ditto -c -k --keepParent "$app" MacPreview/DeskAlive-macOS-Preview.zip
ditto -x -k MacPreview/DeskAlive-macOS-Preview.zip "$dest/check"
codesign --verify --strict "$dest/check/DeskAlive.app"
"$dest/check/DeskAlive.app/Contents/MacOS/DeskAlive" --self-test
cd MacPreview
shasum -a 256 DeskAlive-macOS-Preview.zip | tee SHA256SUMS.txt
