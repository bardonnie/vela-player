# 在 Windows 上打包 x64 便携版，输出 dist\Vela-win-x64.zip
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
if (!(Test-Path native\win-x64\libmpv-2.dll)) { throw 'Missing native\win-x64\libmpv-2.dll, see README.md' }
$out = 'dist\Vela-win-x64'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish src\Vela -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -p:DebugType=none -o $out
if ($LASTEXITCODE) { throw 'publish failed' }
Get-ChildItem $out -Filter *.pdb | Remove-Item
Copy-Item README.md $out
Compress-Archive $out "$out.zip" -Force
Write-Host "Done: $out.zip"
