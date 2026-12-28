#!/bin/sh
# 在 macOS/Linux 上生成 Windows x64 安装程序，输出 dist/VelaSetup-<版本>.exe
# 需要 .NET SDK 10 和 NSIS 3 (macOS: brew install makensis)、mingw-w64 (brew install mingw-w64)
set -eu
cd "$(dirname "$0")/.."
[ -f native/win-x64/libmpv-2.dll ] || { echo "缺少 native/win-x64/libmpv-2.dll，获取方法见 README.md"; exit 1; }
CXX=${CXX:-x86_64-w64-mingw32-g++}
command -v "$CXX" >/dev/null || { echo "缺少 mingw-w64"; exit 1; }
command -v makensis >/dev/null || { echo "缺少 makensis"; exit 1; }
VERSION=$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' src/Vela/Vela.csproj)
SRC="$PWD/dist/app"; LIST="$PWD/dist/uninstall-files.nsh"; SETUP="$PWD/dist/VelaSetup-$VERSION.exe"
rm -rf "$SRC"
dotnet publish src/Vela -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -p:DebugType=none -o "$SRC"
find "$SRC" -name "*.pdb" -delete
"$CXX" -shared -static -Os -s -Wall -o "$SRC/VelaThumb.dll" shellext/VelaThumb.cpp shellext/VelaThumb.def -lgdi32 -lole32 -luuid
# 卸载清单：先删文件，再由深到浅删空目录
(cd "$SRC"
 find . -type f | sed 's|^\./||; s|/|\\|g; s|.*|Delete "$INSTDIR\\&"|'
 find . -mindepth 1 -type d | sort -r | sed 's|^\./||; s|/|\\|g; s|.*|RMDir "$INSTDIR\\&"|') > "$LIST"
# NSIS 在 C locale 下无法读取 UTF-8 脚本
LC_ALL=en_US.UTF-8 makensis -V2 -INPUTCHARSET UTF8 -DVERSION="$VERSION" -DSRC="$SRC" -DOUT="$SETUP" -DFILELIST="$LIST" -DICON="$PWD/src/Vela/Assets/vela.ico" installer/vela.nsi
echo "完成: $SETUP"
