[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+([-.][0-9A-Za-z.-]+)?$')]
    [string] $Version = '1.0.0',

    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',

    [switch] $SkipArchive
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repositoryRoot 'src\ProcessToBurp\ProcessToBurp.csproj'
$artifactRoot = Join-Path $repositoryRoot 'artifacts'
$releaseName = "ProcessToBurp-v$Version-win-x64"
$publishDirectory = Join-Path $artifactRoot $releaseName
$archivePath = Join-Path $artifactRoot "$releaseName.zip"
$thirdPartyDirectory = Join-Path $publishDirectory 'ThirdParty'
$manifestPath = Join-Path $thirdPartyDirectory 'mihomo-manifest.json'
$corePath = Join-Path $thirdPartyDirectory 'mihomo.exe'

if (-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) {
    throw "找不到项目文件：$projectPath"
}

if (Test-Path -LiteralPath $publishDirectory) {
    throw "发布目录已存在，为避免覆盖请先手动处理：$publishDirectory"
}

if (-not $SkipArchive -and (Test-Path -LiteralPath $archivePath)) {
    throw "发布 ZIP 已存在，为避免覆盖请先手动处理：$archivePath"
}

New-Item -ItemType Directory -Path $artifactRoot -Force | Out-Null

dotnet publish $projectPath `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    --output $publishDirectory `
    /p:PublishSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true `
    /p:DebugType=None `
    /p:DebugSymbols=false

$requiredFiles = @(
    (Join-Path $publishDirectory 'ProcessToBurp.exe'),
    (Join-Path $publishDirectory 'README.txt'),
    (Join-Path $publishDirectory 'THIRD_PARTY_NOTICES.md'),
    $corePath,
    (Join-Path $thirdPartyDirectory 'mihomo-LICENSE.txt'),
    $manifestPath
)

foreach ($requiredFile in $requiredFiles) {
    if (-not (Test-Path -LiteralPath $requiredFile -PathType Leaf)) {
        throw "发布输出缺少必需文件：$requiredFile"
    }
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.architecture -ne 'windows-amd64' -or $manifest.fileName -ne 'mihomo.exe') {
    throw 'Mihomo 清单的架构或文件名无效。'
}

$actualCoreHash = (Get-FileHash -LiteralPath $corePath -Algorithm SHA256).Hash
if ($actualCoreHash -ne $manifest.sha256) {
    throw "Mihomo 哈希不匹配。预期 $($manifest.sha256)，实际 $actualCoreHash。"
}

$helpOutput = (& $corePath -h 2>&1 | Out-String)
if ($LASTEXITCODE -ne 0) {
    throw "内置 Mihomo 的 -h 检查失败，退出码 $LASTEXITCODE。"
}

foreach ($requiredOption in @('-d string', '-f string')) {
    if ($helpOutput -notlike "*$requiredOption*") {
        throw "内置 Mihomo 的帮助输出缺少必需参数：$requiredOption"
    }
}

$versionOutput = (& $corePath -v 2>&1 | Out-String)
if ($LASTEXITCODE -ne 0 -or $versionOutput -notlike "*$($manifest.version)*") {
    throw "内置 Mihomo 的版本输出与清单不一致。清单版本：$($manifest.version)"
}

Write-Host "已生成自包含目录：$publishDirectory"
Write-Host "Mihomo $($manifest.version) 的 SHA-256、帮助输出和版本已验证。"

if (-not $SkipArchive) {
    Compress-Archive -LiteralPath $publishDirectory -DestinationPath $archivePath -CompressionLevel Optimal
    Write-Host "已生成便携 ZIP：$archivePath"
}
