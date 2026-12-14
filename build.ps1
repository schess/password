# Сборка и публикация PasswordGen
# Использование:
#   .\build.ps1                — обычная сборка в dist\ (требует .NET Desktop Runtime 8 на целевом ПК)
#   .\build.ps1 -Portable      — плюс portable-сборка в dist-portable\ (работает без установки .NET)
param(
    [string]$Configuration = "Release",
    [switch]$Portable
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "src/PasswordGen/PasswordGen.csproj"

Write-Host "== Сборка ==" -ForegroundColor Cyan
dotnet build (Join-Path $root "PasswordGen.sln") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "Сборка завершилась с ошибкой" }

Write-Host "== Публикация в dist\ (framework-dependent) ==" -ForegroundColor Cyan
dotnet publish $project -c $Configuration -r win-x64 --self-contained false -o (Join-Path $root "dist")
if ($LASTEXITCODE -ne 0) { throw "Публикация завершилась с ошибкой" }
Write-Host "Готово: $(Join-Path $root 'dist\PasswordGen.exe')" -ForegroundColor Green

if ($Portable)
{
    Write-Host "== Публикация в dist-portable\ (self-contained, без .NET на целевом ПК) ==" -ForegroundColor Cyan
    dotnet publish $project -c $Configuration -r win-x64 --self-contained true -o (Join-Path $root "dist-portable")
    if ($LASTEXITCODE -ne 0) { throw "Публикация portable завершилась с ошибкой" }
    Write-Host "Готово: $(Join-Path $root 'dist-portable\PasswordGen.exe')" -ForegroundColor Green
}
