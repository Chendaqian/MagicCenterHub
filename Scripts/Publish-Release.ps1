#requires -Version 7
<#
.SYNOPSIS
    校验更新日志，提交改动并推送 MagicCenterHub 发布标签。
.DESCRIPTION
    从项目读取版本，预览对应更新日志和待提交文件。确认后提交所有改动，
    原子推送当前分支与 v版本 标签，触发 publish.yml 生成两份 ZIP 和 GitHub Release。
    同名标签使用 force-with-lease 更新，推送失败时恢复本地标签。
.PARAMETER CommitMessage
    提交说明，默认使用 chore: release v版本。
.PARAMETER WaitForRelease
    等待发布工作流完成并读取 Release 地址，需要登录 GitHub CLI。
.EXAMPLE
    pwsh -File Scripts/Publish-Release.ps1 -WhatIf
.EXAMPLE
    pwsh -File Scripts/Publish-Release.ps1 -WaitForRelease
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param(
    [string]$Remote = 'origin',
    [string]$CommitMessage,
    [switch]$WaitForRelease
)

$ErrorActionPreference = 'Stop'

$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$project = Join-Path $repo 'src\MagicCenterHub\MagicCenterHub.csproj'

function Invoke-Git {
    param([string[]]$Arguments)

    $result = & git -C $repo @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Git 命令失败：git $($Arguments -join ' ')"
    }
    $result
}

function Invoke-Gh {
    param([string[]]$Arguments)

    $result = & gh @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "GitHub CLI 命令失败：gh $($Arguments -join ' ')"
    }
    $result
}

function Get-ReleaseRun {
    param([string]$Commit)

    $runs = Invoke-Gh -Arguments @(
        'run', 'list', '--repo', $githubRepo, '--workflow', 'publish.yml',
        '--commit', $Commit, '--event', 'push', '--limit', '20',
        '--json', 'databaseId,headBranch,status,conclusion'
    ) | ConvertFrom-Json
    $runs | Where-Object { $_.headBranch -ceq $tag } | Select-Object -First 1
}

$versionOutput = & dotnet msbuild $project -nologo -getProperty:Version -p:Configuration=Release
if ($LASTEXITCODE -ne 0) {
    throw '无法读取项目版本。'
}
$version = ($versionOutput | Out-String).Trim()
if ($version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') {
    throw "项目版本必须为三段式版本号：$version"
}

$notes = & (Join-Path $PSScriptRoot 'Get-ReleaseNotes.ps1') -Version $version
Write-Host $notes

$tag = "v$version"
$tagRef = "refs/tags/$tag"
$branch = Invoke-Git -Arguments @('branch', '--show-current')
if (-not $branch) {
    throw '请切换到要发布的分支。'
}

$pushUrl = Invoke-Git -Arguments @('remote', 'get-url', '--push', $Remote)
if ($WaitForRelease) {
    if ($pushUrl -notmatch '^(?:https://github\.com/|git@github\.com:|ssh://git@github\.com/)([^/]+/[^/]+?)(?:\.git)?/?$') {
        throw "-WaitForRelease 要求远程仓库使用 github.com：$Remote"
    }
    $githubRepo = $Matches[1]
}

$status = @(Invoke-Git -Arguments @('status', '--porcelain=v1', '--untracked-files=all'))
$previousLocalTag = ''
if (Invoke-Git -Arguments @('tag', '--list', $tag)) {
    $previousLocalTag = Invoke-Git -Arguments @('rev-parse', $tagRef)
    Write-Host "本地同名标签 $tag 将重建。"
}

$description = '推送分支与发布标签'
if ($status.Count -gt 0) {
    if (-not $CommitMessage) {
        $CommitMessage = "chore: release $tag"
    }
    Write-Host "将提交以下 $($status.Count) 项改动，提交说明为 $CommitMessage"
    Write-Host ($status -join [Environment]::NewLine)
    $description = '提交所列改动并推送分支与发布标签'
}

if (-not $PSCmdlet.ShouldProcess("$Remote/$branch 与 $tag", "$description，替换已有的同名标签")) {
    return
}

if ($status.Count -gt 0 -and (Invoke-Git -Arguments @('diff', '--name-only', '--diff-filter=U'))) {
    throw '请先解决合并冲突，再执行发布。'
}
$remoteTagLine = Invoke-Git -Arguments @('ls-remote', '--refs', '--tags', $pushUrl, $tagRef)
$previousRemoteTag = ([string]$remoteTagLine -split '\s+', 2)[0]
if ($previousRemoteTag) {
    Write-Host "远程同名标签 $Remote/$tag 将更新。"
}
if ($WaitForRelease) {
    Invoke-Gh -Arguments @('auth', 'status', '--hostname', 'github.com') | Out-Null
}

if ($status.Count -gt 0) {
    Invoke-Git -Arguments @('add', '--all') | Out-Null
    Invoke-Git -Arguments @('commit', '-m', $CommitMessage) | Out-Host
}
$commit = Invoke-Git -Arguments @('rev-parse', 'HEAD')
$previousRunId = 0L
if ($WaitForRelease -and $previousRemoteTag) {
    $previousRunId = [long](Get-ReleaseRun -Commit $commit).databaseId
}

Invoke-Git -Arguments @('tag', '-f', '-a', $tag, '-m', $tag, $commit) | Out-Host
$newTag = Invoke-Git -Arguments @('rev-parse', $tagRef)
try {
    $branchRef = "refs/heads/$branch"
    $lease = "--force-with-lease=${tagRef}:$previousRemoteTag"
    Invoke-Git -Arguments @('push', '--atomic', $lease, $Remote, $branchRef, $tagRef) | Out-Host
}
catch {
    if ($previousLocalTag) {
        Invoke-Git -Arguments @('update-ref', $tagRef, $previousLocalTag, $newTag) | Out-Null
    }
    else {
        Invoke-Git -Arguments @('update-ref', '-d', $tagRef, $newTag) | Out-Null
    }
    throw
}
Write-Host "已推送 $tag，GitHub Actions 将构建发布制品。"

if ($WaitForRelease) {
    $deadline = [DateTime]::UtcNow.AddMinutes(20)
    do {
        $run = Get-ReleaseRun -Commit $commit
        if ($run.databaseId -gt $previousRunId -and $run.status -eq 'completed') {
            if ($run.conclusion -ne 'success') {
                throw "发布工作流 $($run.databaseId) 结束，状态 $($run.conclusion)。"
            }
            Invoke-Gh -Arguments @('release', 'view', $tag, '--repo', $githubRepo, '--json', 'url', '--jq', '.url')
            return
        }
        Start-Sleep -Seconds 10
    } while ([DateTime]::UtcNow -lt $deadline)

    throw "等待 $tag 的发布工作流超时。"
}
