#requires -Version 7
<#
.SYNOPSIS
    生成 MagicCenterHub 的 Windows x64 发布目录和 ZIP 制品。
.DESCRIPTION
    默认从项目读取版本，生成 self-contained 与 framework 两种多文件制品，移除 PDB。
    自包含版内置 .NET，框架依赖版需要 .NET 8 桌面运行时。硬件温度读取仍需要 PawnIO。
    本地执行会关闭同一会话中的应用，完成后在交互终端询问是否启动自包含版。
    CI 环境跳过进程关闭与启动提示。重复打包会覆盖同版本输出。
.PARAMETER Version
    覆盖项目版本，同时用于程序集版本和制品命名。
.PARAMETER OutputRoot
    输出根目录，默认使用仓库下的 release 目录。
.EXAMPLE
    pwsh -File Scripts/Publish-Artifacts.ps1
.EXAMPLE
    pwsh -File Scripts/Publish-Artifacts.ps1 -Version 1.1.1 -OutputRoot D:\out
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [ValidateSet('win-x64')]
    [string]$Runtime = 'win-x64',
    [string]$OutputRoot = (Join-Path $PSScriptRoot '..\release'),
    [string]$Version
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot '..\src\MagicCenterHub\MagicCenterHub.csproj'
$outputRoot = [IO.Path]::GetFullPath($OutputRoot)
if (-not $Version) {
    $versionOutput = & dotnet msbuild $project -nologo -getProperty:Version -p:Configuration=$Configuration
    if ($LASTEXITCODE -ne 0) {
        throw '无法读取项目版本。'
    }
    $Version = ($versionOutput | Out-String).Trim()
}
if ($Version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') {
    throw "项目版本必须为三段式版本号：$Version"
}

$isLocal = -not $env:CI -and -not $env:GITHUB_ACTIONS
if ($isLocal) {
    $sessionId = (Get-Process -Id $PID).SessionId
    $running = Get-Process -Name 'MagicCenterHub' -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -eq $sessionId }

    foreach ($process in $running) {
        Write-Host "正在关闭 MagicCenterHub（PID $($process.Id)）。"
        try {
            if ($process.HasExited) {
                continue
            }
            if ($process.CloseMainWindow() -and $process.WaitForExit(2000)) {
                continue
            }
            if (-not $process.HasExited) {
                Stop-Process -InputObject $process -Force
            }
            if (-not $process.WaitForExit(10000)) {
                throw '等待进程退出超时。'
            }
        }
        catch {
            if (Get-Process -Id $process.Id -ErrorAction SilentlyContinue) {
                throw "无法关闭 MagicCenterHub（PID $($process.Id)）。请从托盘退出应用，或以管理员身份运行 PowerShell。$($_.Exception.Message)"
            }
        }
    }
}

foreach ($variant in 'self-contained', 'framework') {
    $name = "MagicCenterHub-v$Version-$Runtime-$variant"
    $directory = [IO.Path]::GetFullPath((Join-Path $outputRoot $name))
    if ([IO.Path]::GetRelativePath($outputRoot, $directory) -ne $name) {
        throw "制品路径超出输出目录：$directory"
    }
    if (Test-Path -LiteralPath $directory) {
        $existing = Get-Item -LiteralPath $directory -Force
        if (-not $existing.PSIsContainer -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "制品路径必须为普通目录：$directory"
        }
        Remove-Item -LiteralPath $directory -Recurse -Force
    }

    $selfContained = ($variant -eq 'self-contained').ToString().ToLowerInvariant()
    $publishArgs = @(
        'publish', $project, '-c', $Configuration, '-r', $Runtime, '--self-contained', $selfContained,
        "-p:Version=$Version", '-p:DebugType=None', '-p:DebugSymbols=false', '-o', $directory, '-nologo', '-v', 'minimal'
    )
    Write-Host "发布 $name"
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        throw "发布 $name 失败，退出码 $LASTEXITCODE。"
    }

    Get-ChildItem -LiteralPath $directory -Recurse -File -Filter '*.pdb' |
        Remove-Item -Force

    foreach ($file in 'MagicCenterHub.exe', 'MagicCenterHub.dll', 'LibreHardwareMonitorLib.dll') {
        if (-not (Test-Path -LiteralPath (Join-Path $directory $file) -PathType Leaf)) {
            throw "制品 $name 缺少 $file。"
        }
    }
    $assemblyVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $directory 'MagicCenterHub.dll')).Version
    if ($assemblyVersion.ToString() -ne "$Version.0") {
        throw "制品 $name 的程序集版本为 $assemblyVersion。"
    }
    $archive = Join-Path $outputRoot "$name.zip"
    if (Test-Path -LiteralPath $archive) {
        Remove-Item -LiteralPath $archive -Force
    }
    $zipRoot = "MagicCenterHub-$Runtime-$variant"
    $zip = [IO.Compression.ZipFile]::Open($archive, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $directory -Recurse -File) {
            $relativePath = [IO.Path]::GetRelativePath($directory, $file.FullName).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, $file.FullName, "$zipRoot/$relativePath", [IO.Compression.CompressionLevel]::Optimal)
        }
    }
    finally {
        $zip.Dispose()
    }
    $sizeMiB = [Math]::Round((Get-Item -LiteralPath $archive).Length / 1MB, 1)
    Write-Host "已生成 $directory"
    Write-Host "已生成 $archive（$sizeMiB MiB）"
}

if ($isLocal -and -not [Console]::IsInputRedirected) {
    $choice = Read-Host '是否启动新打包的 MagicCenterHub 自包含版？（y/N）'
    if ($choice -match '^\s*(y|yes)\s*$') {
        $directory = Join-Path $outputRoot "MagicCenterHub-v$Version-$Runtime-self-contained"
        try {
            Start-Process -FilePath (Join-Path $directory 'MagicCenterHub.exe') -WorkingDirectory $directory -WindowStyle Hidden
        }
        catch {
            Write-Warning "制品已生成，启动 MagicCenterHub 失败。$($_.Exception.Message)"
        }
    }
}
