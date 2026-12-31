param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../artifacts/desktop'))

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/PixelBar.App/PixelBar.App.csproj'
$version = dotnet msbuild $project -nologo -getProperty:ForkVersion
if ($LASTEXITCODE -or $version -notmatch '^\d+(\.\d+){4}$') { throw '无法确定发布版本' }
$outDir = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
$stage = Join-Path $root ('publish/desktop-' + [guid]::NewGuid().ToString('N'))
foreach ($variant in 'self-contained', 'shared-runtime') {
    $bundled = $variant -eq 'self-contained'
    $folder = Join-Path $stage $variant
    $name = "PixelBar.App-v$version-win-x64-$variant"
    $zip = Join-Path $outDir "$name.zip"
    dotnet publish $project -c Release -r win-x64 --self-contained $bundled.ToString().ToLowerInvariant() `
        -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishReadyToRun=false `
        -p:DebugType=None -p:DebugSymbols=false -o $folder
    if ($LASTEXITCODE) { throw "发布失败 $name" }
    foreach ($file in 'PixelBar.App.exe','PixelBar.App.pri','PixelBar.Sdk.dll','Assets/AppIcon.ico') {
        if (!(Test-Path -LiteralPath (Join-Path $folder $file))) { throw "缺少 $file" }
    }
    if ((Test-Path -LiteralPath (Join-Path $folder 'coreclr.dll')) -ne $bundled) { throw '运行时类型不符' }
    if ((Get-Item -LiteralPath (Join-Path $folder 'PixelBar.App.exe')).VersionInfo.ProductVersion -ne $version) { throw '版本不符' }
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE'),(Join-Path $root 'THIRD_PARTY_NOTICES.md') -Destination $folder
    $tip = if ($bundled) { '本版已包含 .NET 运行时。' } else { '本版需要 .NET 10 Desktop Runtime x64。下载地址 https://dotnet.microsoft.com/download/dotnet/10.0' }
    "PixelBar $version Windows x64`r`n$tip`r`n请完整解压到新文件夹，退出旧版后运行 PixelBar.App.exe。请保留原文件名和同目录下的文件。" |
        Set-Content -LiteralPath (Join-Path $folder '使用说明.txt') -Encoding utf8BOM
    $archive = Join-Path $stage "$name.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($folder, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
    Copy-Item -LiteralPath $archive -Destination $zip -Force
    Get-FileHash -LiteralPath $zip
}
