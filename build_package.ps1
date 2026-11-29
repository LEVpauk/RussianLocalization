# Builds the DLL and a Thunderstore zip into dist\
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet build RussianLocalization.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

if (Test-Path "dist") { Remove-Item "dist" -Recurse -Force }
$stage = Join-Path $PSScriptRoot "dist\stage"
New-Item -ItemType Directory -Path $stage | Out-Null

Copy-Item "package\*" $stage
Copy-Item "bin\Release\net472\RussianLocalization.dll" $stage

$version = (Get-Content "package\manifest.json" -Raw | ConvertFrom-Json).version_number
$zip = Join-Path $PSScriptRoot "dist\RussianLocalization-$version.zip"
Compress-Archive -Path "$stage\*" -DestinationPath $zip
Write-Host "Done: $zip"
