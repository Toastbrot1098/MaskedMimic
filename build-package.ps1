# Baut das Thunderstore-Paket: dist\MaskedMimic-<version>.zip
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

dotnet build src\MaskedMimic -c Release | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen" }

$manifest = Get-Content package\manifest.json -Raw | ConvertFrom-Json
$version = $manifest.version_number
$stage = Join-Path $root "dist\stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null

Copy-Item package\manifest.json, package\README.md, package\CHANGELOG.md, package\icon.png $stage
Copy-Item src\MaskedMimic\bin\Release\netstandard2.1\MaskedMimic.dll $stage

$zip = Join-Path $root "dist\MaskedMimic-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
Remove-Item $stage -Recurse -Force
Write-Host "Fertig: $zip"