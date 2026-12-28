# Builds the Windows x64 installer: dist\VelaSetup-<version>.exe
# Needs .NET SDK 10, NSIS 3 (https://nsis.sourceforge.io) and mingw-w64 g++ on PATH
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
$root = (Get-Location).Path
if (!(Test-Path native\win-x64\libmpv-2.dll)) { throw 'Missing native\win-x64\libmpv-2.dll, see README.md' }
$nsis = (Get-Command makensis -ErrorAction SilentlyContinue).Source
if (!$nsis) { $nsis = "${env:ProgramFiles(x86)}\NSIS\makensis.exe" }
if (!(Test-Path $nsis)) { throw 'NSIS 3 not found' }
$cxx = (Get-Command x86_64-w64-mingw32-g++, g++ -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$cxx) { throw 'mingw-w64 g++ not found' }
$version = ([xml](Get-Content src\Vela\Vela.csproj)).SelectSingleNode('//Version').InnerText
$src = "$root\dist\app"; $list = "$root\dist\uninstall-files.nsh"; $setup = "$root\dist\VelaSetup-$version.exe"
if (Test-Path $src) { Remove-Item $src -Recurse -Force }
dotnet publish src\Vela -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -p:DebugType=none -o $src
if ($LASTEXITCODE) { throw 'publish failed' }
Get-ChildItem $src -Recurse -Filter *.pdb | Remove-Item
& $cxx -shared -static -Os -s -o "$src\VelaThumb.dll" shellext\VelaThumb.cpp shellext\VelaThumb.def -lgdi32 -lole32 -luuid
if ($LASTEXITCODE) { throw 'VelaThumb build failed' }
$lines = @(Get-ChildItem $src -Recurse -File | ForEach-Object { 'Delete "$INSTDIR\' + $_.FullName.Substring($src.Length + 1) + '"' })
$lines += @(Get-ChildItem $src -Recurse -Directory | Sort-Object FullName -Descending | ForEach-Object { 'RMDir "$INSTDIR\' + $_.FullName.Substring($src.Length + 1) + '"' })
$lines | Set-Content $list -Encoding ascii
& $nsis /V2 /INPUTCHARSET UTF8 "/DVERSION=$version" "/DSRC=$src" "/DOUT=$setup" "/DFILELIST=$list" "/DICON=$root\src\Vela\Assets\vela.ico" installer\vela.nsi
if ($LASTEXITCODE) { throw 'makensis failed' }
Write-Host "Done: $setup"
