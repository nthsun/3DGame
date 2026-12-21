#!/bin/sh
set -eu
root=$(cd "$(dirname "$0")/../.." && pwd)
output="$root/Assets/_Project/Plugins/macOS/libShadowArenaHandVision.dylib"
mkdir -p "$(dirname "$output")"
xcrun clang -isysroot "${SDKROOT:-$(xcrun --sdk macosx --show-sdk-path)}" -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -fobjc-arc -O2 -dynamiclib \
    -framework Foundation -framework AVFoundation -framework CoreVideo -framework ImageIO -framework Vision \
    -install_name @rpath/libShadowArenaHandVision.dylib "$root/Tools/HandVision/HandVision.m" -o "$output"
codesign --force --sign - "$output"
