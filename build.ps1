# Сборка и публикация PasswordGen
# Использование: .\build.ps1 [-Configuration Release]
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host "== Сборка ==" -ForegroundColor Cyan
dotnet build (Join-Path $root "PasswordGen.sln") -c $Configuration

Write-Host "== Публикация в dist\ ==" -ForegroundColor Cyan
dotnet publish (Join-Path $root "src/PasswordGen/PasswordGen.csproj") `
    -c $Configuration -r win-x64 --self-contained false -o (Join-Path $root "dist")

Write-Host "Готово: $(Join-Path $root 'dist\PasswordGen.exe')" -ForegroundColor Green
