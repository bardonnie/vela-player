#!/bin/sh
# 在 macOS/Linux 上交叉打包 Windows x64 便携版，输出 dist/Vela-win-x64.zip
set -eu
cd "$(dirname "$0")/.."
[ -f native/win-x64/libmpv-2.dll ] || { echo "缺少 native/win-x64/libmpv-2.dll，获取方法见 README.md"; exit 1; }
OUT=dist/Vela-win-x64
rm -rf "$OUT" "$OUT.zip"
dotnet publish src/Vela -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -p:DebugType=none -o "$OUT"
find "$OUT" -name "*.pdb" -delete
cp README.md "$OUT/"
(cd dist && zip -qr Vela-win-x64.zip Vela-win-x64)
echo "完成: $OUT.zip"
