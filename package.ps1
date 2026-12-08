# Build release artifacts into dist\: MemeText-<ver>.msi and MemeText-<ver>.zip (forum-style DLL zip).
param([string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

dotnet build "$root\src\MemeText.csproj" -c Release -p:Version=$Version | Out-Host
if ($LASTEXITCODE) { throw 'plugin build failed' }
dotnet build "$root\installer\MemeText.Installer.wixproj" -c Release -p:Version=$Version | Out-Host
if ($LASTEXITCODE) { throw 'installer build failed' }

$msi = Get-ChildItem "$root\installer\bin" -Recurse -Filter MemeText.msi | Sort-Object LastWriteTime | Select-Object -Last 1
Copy-Item $msi.FullName "$dist\MemeText-$Version.msi" -Force

$stage = Join-Path $dist 'zip-stage'
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $stage | Out-Null
Copy-Item "$root\src\bin\Release\net11.0-windows\MemeText.dll" $stage
Copy-Item "$root\installer\README.txt" $stage
Compress-Archive -Path "$stage\*" -DestinationPath "$dist\MemeText-$Version.zip" -Force
Remove-Item $stage -Recurse -Force
Get-ChildItem $dist | Select-Object Name, Length
