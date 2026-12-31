# 本地构建安装包（需已安装 Inno Setup 6）
# 用法: ./scripts/build-installer.ps1 [-CompilerPath <ISCC.exe>]

param(
    [string]$Version,
    [string]$CompilerPath
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$PublishDir = Join-Path $Root "publish\app-install"
$Iss = Join-Path $Root "installer\PixelBar.iss"

$project = Join-Path $Root "src/PixelBar.App/PixelBar.App.csproj"
$forkVersion = dotnet msbuild $project -getProperty:ForkVersion -nologo
if ($LASTEXITCODE -ne 0 -or !$forkVersion) { throw "无法读取发布版本" }
if (!$Version) { $Version = $forkVersion }
if ($Version -ne $forkVersion) { throw "安装器版本应与项目版本 $forkVersion 一致。" }

$Iscc = @(
    $CompilerPath
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1

if (-not $Iscc) {
    throw "未找到 Inno Setup 6。请从 https://jrsoftware.org/isdl.php 安装。"
}

Write-Host "Publishing PixelBar.App (folder) v$Version ..."
dotnet publish (Join-Path $Root "src\PixelBar.App\PixelBar.App.csproj") `
    -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=false `
    -p:PublishTrimmed=false `
    -p:EnableMsixTooling=true `
    -p:DebugType=None -p:DebugSymbols=false `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) { throw "应用发布失败。" }
Write-Host "Compiling installer ..."
& $Iscc $Iss "/DMyAppVersion=$Version" "/DPublishDir=$PublishDir"
if ($LASTEXITCODE -ne 0) { throw "安装器编译失败。" }
Write-Host "Done: artifacts\PixelBar.App-v$Version-setup.exe"
