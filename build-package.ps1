# Baut das Thunderstore-Paket: dist\MaskedMimic-<version>.zip
# Store-Version: ohne Stimm-Code (NOVOICE), Englisch, keine persoenlichen Daten, keine Pfade in der DLL.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

$storeOut = Join-Path $root "dist\store-build"
if (Test-Path $storeOut) { Remove-Item $storeOut -Recurse -Force }
dotnet build src\MaskedMimic -c Release "-p:ExtraDefineConstants=THUNDERSTORE%3BNOVOICE" -p:ProfileRoot= -p:DebugType=none -p:DebugSymbols=false "-p:PathMap=$root=." -o $storeOut | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen" }

$manifest = Get-Content package\manifest.json -Raw | ConvertFrom-Json
$version = $manifest.version_number
$stage = Join-Path $root "dist\stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null

Copy-Item package\manifest.json, package\README.md, package\CHANGELOG.md, package\icon.png $stage
Copy-Item (Join-Path $storeOut "MaskedMimic.dll") $stage

$zip = Join-Path $root "dist\MaskedMimic-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
Remove-Item $stage -Recurse -Force
Remove-Item $storeOut -Recurse -Force

# Normale Entwickler-Version wiederherstellen (kopiert sie auch wieder ins Dev-Profil)
dotnet build src\MaskedMimic -c Release | Out-Null
Write-Host "Fertig: $zip"