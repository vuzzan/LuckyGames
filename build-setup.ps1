$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dotnet = if (Test-Path "G:\dotnet\dotnet.exe") { "G:\dotnet\dotnet.exe" } else { "dotnet" }
$publish = Join-Path $root "artifacts\publish\win-x64"
$iscc = Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"

& $dotnet publish (Join-Path $root "src\LuckyGames.App\LuckyGames.App.csproj") `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $publish

if (-not (Test-Path $iscc)) {
    throw "Không thấy ISCC.exe. Cài Inno Setup 6 trước."
}

& $iscc (Join-Path $root "installer\LuckyGames.iss")
Write-Output "Setup: $(Join-Path $root 'artifacts\LuckyGames-Setup.exe')"
