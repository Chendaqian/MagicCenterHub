# PowerShell 7。-LedMode 发送灯效，-Notification 从标准输入读取通知。
param(
    [Parameter(Mandatory, ParameterSetName='Led')]
    [ValidateRange(0, 19)]
    [int]$LedMode,
    [Parameter(Mandatory, ParameterSetName='Notification')]
    [switch]$Notification,
    [string]$Message = "",
    [string]$Sound = "Default",
    [switch]$NoNotify,
    [ValidateSet("claudecode", "codex")]
    [string]$Agent = "claudecode",
    [switch]$EnableLog,
    [switch]$Worker
)
$ErrorActionPreference = 'Stop'

function Write-HookLog {
    param([string]$Text)
    if ($EnableLog) {
        "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') - $Text" |
            Out-File -FilePath (Join-Path $env:TEMP 'magichook-debug.log') -Append -Encoding UTF8 -ErrorAction SilentlyContinue
    }
}

if (-not $Notification) {
    $pipe = $null
    $timeout = [System.Threading.CancellationTokenSource]::new(300)
    try {
        $pipe = [System.IO.Pipes.NamedPipeClientStream]::new('.', 'ClaudeCodeMagicCenterHub',
            [System.IO.Pipes.PipeDirection]::Out, [System.IO.Pipes.PipeOptions]::Asynchronous)
        $pipe.Connect(150)
        $bytes = [System.Text.Encoding]::UTF8.GetBytes(('{"ledMode":' + $LedMode + "}`n"))
        $pipe.WriteAsync($bytes, 0, $bytes.Length, $timeout.Token).GetAwaiter().GetResult() | Out-Null
        Write-HookLog "LED $LedMode"
    } catch {
        Write-HookLog "LED Error: $_"
    } finally {
        ${pipe}?.Dispose()
        $timeout.Dispose()
    }
} elseif (-not $Worker) {
    try {
        $Message = ([Console]::In.ReadToEnd() | ConvertFrom-Json).message
    } catch {
        Write-HookLog "Notification Error: $_"
        exit 0
    }
}

if ($NoNotify -or [string]::IsNullOrWhiteSpace($Message)) {
    exit 0
}

if (-not $Worker) {
    function ConvertTo-ProcessArgument {
        param([AllowEmptyString()][string]$Value)

        if ($null -eq $Value) {
            return '""'
        }

        $escaped = $Value -replace '(\\*)"', '$1$1\"'
        $escaped = $escaped -replace '(\\+)$', '$1$1'
        return '"' + $escaped + '"'
    }

    $workerArguments = @(
        '-NoProfile', '-NonInteractive', '-File', $PSCommandPath,
        '-Notification', '-Worker', '-Message', $Message, '-Sound', $Sound, '-Agent', $Agent
    )
    if ($EnableLog) {
        $workerArguments += '-EnableLog'
    }

    try {
        $argumentLine = ($workerArguments | ForEach-Object { ConvertTo-ProcessArgument $_ }) -join ' '
        Start-Process -FilePath 'pwsh' -ArgumentList $argumentLine -WorkingDirectory (Get-Location).Path -WindowStyle Hidden
    } catch {
        Write-HookLog "Worker Error: $_"
    }
    exit 0
}

try {
    Import-Module BurntToast
    $title = Split-Path -Leaf (Get-Location).Path
    $iconName = if ($Agent -eq 'codex') { 'Codex.png' } else { 'Claude.png' }
    $icon = Join-Path $PSScriptRoot "..\Resources\$iconName"
    New-BurntToastNotification -Text $title, $Message -AppLogo $icon -Sound $Sound | Out-Null
    Write-HookLog 'Toast sent'
} catch {
    Write-HookLog "Toast Error: $_"
}
exit 0
