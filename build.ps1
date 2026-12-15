# Build MiniBrowser -> dist\MiniBrowser-Setup-1.0.0.exe
# Yeu cau: .NET 8 SDK (dotnet) va NSIS (makensis trong PATH)
$ErrorActionPreference = "Stop"

Remove-Item -Recurse -Force publish, dist -ErrorAction SilentlyContinue
dotnet publish MiniBrowser.csproj -c Release -r win-x64 --self-contained true -o publish
New-Item -ItemType Directory -Force dist | Out-Null
makensis /V2 installer.nsi

Write-Host "Done: dist\MiniBrowser-Setup-1.0.0.exe"
