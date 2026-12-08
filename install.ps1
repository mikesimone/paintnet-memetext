# Build MemeText and copy it into the per-user Paint.NET Effects folder.
# Restart Paint.NET afterwards; it only scans plugins at startup.
$ErrorActionPreference = 'Stop'
dotnet build "$PSScriptRoot\src\MemeText.csproj" -c Release | Out-Host
if ($LASTEXITCODE) { throw "build failed" }
$dest = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'paint.net App Files\Effects'
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "$PSScriptRoot\src\bin\Release\net11.0-windows\MemeText.dll" $dest -Force
"Installed to $dest\MemeText.dll"
if (Get-Process paintdotnet -ErrorAction SilentlyContinue) { "Paint.NET is running: restart it to load the new version." }
