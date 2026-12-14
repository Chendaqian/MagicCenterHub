#requires -Version 7
<#
.SYNOPSIS
    从 CHANGELOG.md 提取指定版本的发布说明。
.DESCRIPTION
    检查版本章节唯一、日期有效且正文非空。版本标题采用 ## 1.1.1 - 2026-12-14。
.EXAMPLE
    pwsh -File Scripts/Get-ReleaseNotes.ps1 -Version 1.1.1
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,
    [string]$ChangelogPath = (Join-Path $PSScriptRoot '..\CHANGELOG.md')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $ChangelogPath -PathType Leaf)) {
    throw "找不到更新日志：$ChangelogPath"
}

$content = [string](Get-Content -LiteralPath $ChangelogPath -Raw -Encoding UTF8)
$sections = [regex]::Split($content, '(?m)(?=^#{1,2}[ \t]+)')
$versionPrefix = '^##[ \t]+v?' + [regex]::Escape($Version) + '(?=[ \t\r\n]|$)'
$matchesForVersion = @($sections | Where-Object { $_ -cmatch $versionPrefix })
if ($matchesForVersion.Count -ne 1) {
    throw "CHANGELOG.md 必须包含且仅包含一个 $Version 版本章节，实际找到 $($matchesForVersion.Count) 个。"
}

$section = $matchesForVersion[0].TrimEnd()
$heading, $body = $section -split '\r?\n', 2
$headingPattern = $versionPrefix + '[ \t]+-[ \t]+(?<date>\d{4}-\d{2}-\d{2})[ \t]*$'
if ($heading -cnotmatch $headingPattern) {
    throw "版本 $Version 的标题格式应为 ## $Version - YYYY-MM-DD。"
}

$date = [DateTime]::MinValue
if (-not [DateTime]::TryParseExact($Matches.date, 'yyyy-MM-dd',
    [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$date)) {
    throw "版本 $Version 的日期无效。"
}

if ([string]::IsNullOrWhiteSpace(($body -replace '(?m)^#{1,6}[ \t]+[^\r\n]*', ''))) {
    throw "CHANGELOG.md 中 $Version 的版本正文为空。"
}

$section
