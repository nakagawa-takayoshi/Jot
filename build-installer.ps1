param(
    [string]$Version = "1.0.0",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$publishDir = Join-Path $root "publish"
$project = Join-Path $root "Jot.App\Jot.App.csproj"
$script = Join-Path $root "installer\Jot.iss"

$isccCandidates = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1),
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) }

if (-not $isccCandidates) {
    throw "ISCC.exe が見つかりません。'winget install JRSoftware.InnoSetup' で導入してください。"
}
$iscc = $isccCandidates | Select-Object -First 1

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

dotnet publish $project -c Release -r win-x64 --self-contained $($SelfContained.IsPresent.ToString().ToLower()) -p:Version=$Version -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish に失敗しました。" }

& $iscc "/DAppVersion=$Version" "/DPublishDir=$publishDir" $script
if ($LASTEXITCODE -ne 0) { throw "ISCC に失敗しました。" }

Write-Host "完成: $(Join-Path $root 'installer\output\Jot.Setup.exe')"
