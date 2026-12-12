param(
    [ValidateRange(1, 1000000)]
    [int]$SampleCount = 20
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$probePath = Join-Path $PSScriptRoot 'bin/Release/net8.0-windows/win-x64/Intel358HMonitorTest.dll'
$logDirectory = Join-Path $repoRoot 'logs'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$exitCode = 1
try {
    & 'C:/Program Files/dotnet/dotnet.exe' $probePath $SampleCount (Join-Path $logDirectory '358h-admin.csv') 2>&1 |
        Out-File -Encoding UTF8 -LiteralPath (Join-Path $logDirectory '358h-admin.console.log')
    $exitCode = $LASTEXITCODE
} catch {
    $_ | Out-String | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $logDirectory '358h-admin.error.log')
} finally {
    $exitCode | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $logDirectory '358h-admin.exit.txt')
}
exit $exitCode
