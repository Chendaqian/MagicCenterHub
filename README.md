# MagicCenterHub 🚦

<div align="center">
    <img width="300" height="236"  alt="PixPin_2026-06-13_19-40-09" src="https://github.com/user-attachments/assets/ff76e92f-a932-449c-ae15-31b27944fd02" />
</div>

A Windows desktop monitoring widget with real-time hardware metrics and Claude Code hook LED indicator.

[中文文档](https://github.com/Chendaqian/MagicCenterHub/blob/master/README.zh-CN.md) · [User guide / Wiki]([wiki/wiki.md](https://github.com/Chendaqian/MagicCenterHub/wiki))

[![.NET 8](https://img.shields.io/badge/.NET-8-blue)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-purple)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![Windows](https://img.shields.io/badge/Platform-Windows-0078d4)](https://www.microsoft.com/windows)
[![GitHub Release](https://img.shields.io/github/v/release/ChenDaqian/MagicCenterHub?label=Release)](https://github.com/ChenDaqian/MagicCenterHub/releases/latest)
[![Build Status](https://img.shields.io/github/actions/workflow/status/ChenDaqian/MagicCenterHub/publish.yml?label=Build)](https://github.com/ChenDaqian/MagicCenterHub/actions/workflows/publish.yml)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![GitHub Stars](https://img.shields.io/github/stars/ChenDaqian/MagicCenterHub?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/stargazers)
[![GitHub Downloads](https://img.shields.io/github/downloads/ChenDaqian/MagicCenterHub/total?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/releases/latest)
[![GitHub Last Commit](https://img.shields.io/github/last-commit/ChenDaqian/MagicCenterHub?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/commits/master)

## Features

<img width="1418" height="279" alt="AIHUD" src="https://github.com/user-attachments/assets/9807456f-9da9-4163-afa2-574af535069d" />


### Hardware Monitoring
- **CPU** — Usage, package temperature, highest current core clock
- **GPU** — Usage, core temperature and clock
- **Memory** — Used/Total, Usage Percentage
- **Battery** — Power Consumption
- **Disk** — Read/Write Speed
- **Network** — Upload/Download Speed

### LED Effect Indicator
Three-color LED (Red/Yellow/Green) reflects Claude Code tool call status in real-time, supporting 20 effect modes:

| # | Mode | Description |
|---|------|-------------|
| 0 | All Off | All LEDs off |
| 1 | All Flash | All LEDs flash in sync |
| 2 | Green Flash | Green LED flashing |
| 3 | Red Flash | Red LED flashing |
| 4 | Yellow Flash | Yellow LED flashing |
| 5 | Green On | Green LED steady |
| 6 | Red On | Red LED steady |
| 7 | Yellow On | Yellow LED steady |
| 8 | All On | All LEDs steady |
| 9 | Police | Red/Green alternating + Yellow independent flash |
| 10 | Heartbeat | Heart rhythm simulation |
| 11 | SOS | Morse code distress signal |
| 12 | Breathing | Three-color rotating breath |
| 13 | Firefly | Three LEDs independent chaotic breathing |
| 14 | ECG | ECG waveform simulation |
| 15 | Phase Chase | Three-color chasing strobe |
| 16 | Strobe Chase | Green→Yellow→Red sequential strobe |
| 17 | Taichi | Yin-Yang breathing |
| 18 | HELLO | Morse code broadcast |
| 19 | Radar | Scan and lock |

### Hook Event Mapping

| Claude Code Event | LED Mode | Notification |
|-------------------|----------|-------------|
| PreToolUse | 2 - Green Flash | — |
| UserPromptSubmit | 2 - Green Flash | — |
| PermissionRequest | 4 - Yellow Flash | — |
| PostToolUseFailure | 3 - Red Flash | — |
| Stop | 5 - Green On | — |
| SessionStart | 17 - Taichi | — |
| SessionEnd | 17 - Taichi | — |
| Notification | — | BurntToast Windows notification |

> LED mapping is configured in `hooks/claude-code-settings-example.json`, not hardcoded in the application.
> Notification events use BurntToast to display Windows toast notifications via the `Notification` hook.

## Tech Stack

- **Language**: C# 7.3 (.NET 8, net8.0-windows)
- **UI**: WPF
- **Hardware Data**: [LibreHardwareMonitorLib with the Panther Lake GT patch](tools/Intel358HMonitorTest/README.md)
- **Serialization**: Newtonsoft.Json

## Project Structure

```
src/MagicCenterHub/
├── App.xaml / App.xaml.cs              # Entry: single instance, tray icon, auto-start
├── MainWindow.xaml / .cs               # Main window: 1428x284 layout, LED animation loop
├── SettingsWindow.xaml / .cs           # Settings and LED tests
├── Utils/
│   ├── PercentToWidthConverter.cs      # Progress bar percentage→width converter
│   └── IconHelper.cs                   # Icon generation utility
├── Models/
│   ├── Settings.cs                     # Configuration model
│   ├── HardwareData.cs                 # Hardware data model
│   └── LedMode.cs                      # 20 LED effect modes enum
├── Services/
│   ├── SettingsService.cs              # JSON config persistence
│   ├── LibreHardwareProvider.cs        # LibreHardwareMonitor sensor mapping
│   ├── HardwareMonitorService.cs       # Background polling and resume handling
│   └── NamedPipeListenerService.cs     # Named pipe hook listener
├── Effects/
│   ├── ILedEffect.cs                   # LED effect interface
│   ├── LedEffects.cs                   # 20 LED effect implementations
│   └── LedEffectFactory.cs             # Factory pattern for effects
├── ViewModels/
│   └── MainViewModel.cs                # Data binding + color thresholds
├── Resources/
│   ├── MagicCenterHub.ico              # Tray icon
│   └── Claude.png                      # Notification icon
└── hooks/
    ├── send-hook.ps1                   # Hook script: LED control via named pipe
    ├── claude-code-settings-example.json  # Claude Code hooks configuration example
    └── sound-test.ps1                  # Sound effect test tool
```

## Configuration

Config file path: `%AppData%\MagicCenterHub\settings.json`

| Field | Description | Default |
|-------|-------------|---------|
| WindowLeft | Window X position | -1499 |
| WindowTop | Window Y position | -769 |
| WindowTopMost | Always on top | true |
| PollIntervalMs | Hardware polling interval (ms) | 3000 |
| CpuMaxTempC | CPU max temperature | 100 |
| GpuMaxTempC | GPU max temperature | 95 |
| ColorThresholds.UsageGreen | Usage green threshold (%) | 50 |
| ColorThresholds.UsageYellow | Usage yellow threshold (%) | 80 |
| ColorThresholds.TempGreen | Temperature green threshold (°C) | 60 |
| ColorThresholds.TempYellow | Temperature yellow threshold (°C) | 80 |
| PositionPresets | Window position presets list | [] |
| DefaultLedMode | Default LED effect mode (0-19, applied on startup and idle restore) | 17 |
| LedIdleRestoreSeconds | LED idle restore time in seconds (0 = disabled) | 600 |

The Settings window provides five sections: General, Window Position, Hardware Monitoring, LED Effects, and About. LED effect testing is available below the LED effect settings.

## Prerequisites

1. **[PawnIO](https://pawnio.eu/)** — Install the signed driver for CPU and Intel graphics temperatures. MagicCenterHub includes the monitoring library.
2. **Administrator privileges** — Run MagicCenterHub as administrator to read hardware sensors. Unavailable readings show N/A.
3. **Lenovo MagicBay HUD** — Small secondary display, see [Lenovo MagicBay HUD](https://support.lenovo.com/us/zc/accessories/acc500406)

## HUD Auto-Start

When the Lenovo MagicBay HUD is connected, MagicCenterHub launches automatically; when disconnected, it shuts down automatically.

Script: [`Scripts/Monitor-HUD.ps1`](Scripts/Monitor-HUD.ps1)

### How It Works

1. Windows logs Event ID 1010 (device removed) in `Microsoft-Windows-Kernel-PnP/Device Management` when the HUD is unplugged
2. A Task Scheduler task triggers on this event and runs the script
3. The script kills the MagicCenterHub process immediately on disconnect
4. It then polls every 2 seconds (up to 120s) waiting for the device to reappear
5. Once reconnected, it waits 10 seconds for device initialization, then launches MagicCenterHub
6. A login trigger also checks on user login in case the HUD is already connected

### Create Scheduled Task (Manual)

Run in an **elevated PowerShell**:

```powershell
$AppPath = "D:\Source\Repos\MagicCenterHub\src\MagicCenterHub\bin\Debug\net8.0-windows\MagicCenterHub.exe"
$ScriptPath = "D:\Source\Repos\MagicCenterHub\Scripts\Monitor-HUD.ps1"

$action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument "-WindowStyle Hidden -ExecutionPolicy Bypass -File `"$ScriptPath`""

# Event trigger: fires on device removal (Event ID 1010)
$CIMTriggerClass = Get-CimClass -ClassName MSFT_TaskEventTrigger -Namespace Root/Microsoft/Windows/TaskScheduler
$eventTrigger = New-CimInstance -CimClass $CIMTriggerClass -ClientOnly
$eventTrigger.Subscription = '<QueryList><Query Id="0" Path="Microsoft-Windows-Kernel-PnP/Device Management"><Select Path="Microsoft-Windows-Kernel-PnP/Device Management">*[System[(EventID=1010)]] and *[EventData[Data[@Name="DeviceInstanceId"] and (Data="USB\VID_17EF&amp;PID_1117\20616172")]]</Select></Query></QueryList>'
$eventTrigger.Delay = "PT5S"
$eventTrigger.Enabled = $true

$loginTrigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::FromSeconds(30))

Register-ScheduledTask -TaskName "Monitor-HUD" -Action $action -Trigger @($eventTrigger, $loginTrigger) -Settings $settings -Force
```

## Build and release

Run the following at the repository root with PowerShell 7.

```powershell
pwsh -File Scripts/Publish-Artifacts.ps1
```

The script uses the version in `src/MagicCenterHub/MagicCenterHub.csproj` and creates two Windows x64 folders under `release/`, both without `.pdb` files. Run `MagicCenterHub.exe` from either folder.

- `MagicCenterHub-v<version>-win-x64-self-contained` includes the .NET runtime.
- `MagicCenterHub-v<version>-win-x64-framework` requires the .NET 8 Desktop Runtime.

ZIP file names include the version, while the top-level folder inside each ZIP does not (`MagicCenterHub-win-x64-self-contained` / `MagicCenterHub-win-x64-framework`). Extract updates over the same folder to keep the autostart path valid.

A local publish closes the running MagicCenterHub before packaging and offers to start the self-contained build afterward. If the app is running as administrator, run PowerShell as administrator or exit the app from its tray menu first.

For a GitHub release, set the project version and add the matching dated section to [CHANGELOG.md](CHANGELOG.md). Preview the release notes and files with `pwsh -File Scripts/Publish-Release.ps1 -WhatIf`. The release command asks for confirmation, commits all listed changes, and pushes the branch and version tag together. An existing tag for that version is rebuilt at the release commit. `-CommitMessage` sets a custom commit message. With an authenticated GitHub CLI, `-WaitForRelease` also waits for GitHub Actions and verifies the Release. GitHub Actions attaches both ZIP files.

## Named Pipe Protocol

- Pipe name: `\\.\pipe\ClaudeCodeMagicCenterHub`
- Message format: `{"ledMode": N}` (N = 0-19, LED effect mode number)
- Test command: `powershell -File send-hook.ps1 -LedMode 2`

> The mapping from Claude Code events to LED mode numbers is configured in `hooks/claude-code-settings-example.json`.

## Contributors

<a href="https://github.com/Chendaqian/MagicCenterHub/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=Chendaqian/MagicCenterHub" />
</a>

## Star History

<a href="https://www.star-history.com/?repos=Chendaqian%2FMagicCenterHub&type=date&legend=top-left">
 <picture>
   <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=Chendaqian/MagicCenterHub&type=date&theme=dark&legend=top-left&sealed_token=vOSx2QCsNSXYCVqkOtzjJyf6nSAkoZxEgSDBHPrjKUuFtQgLAgnaFoZsFa3YOTCmiEOQ7ZfLaIAtwREiOTLC05Vjd6wUz9EVQReVpE5aA_9J8xvJGSj8u8I1oF1mt1pTi16wLuCXTJbFCNvLauKK3_UUpy5I6p6_649rodt8lpVVSDWJgcjwrl-7MLiM" />
   <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=Chendaqian/MagicCenterHub&type=date&legend=top-left&sealed_token=vOSx2QCsNSXYCVqkOtzjJyf6nSAkoZxEgSDBHPrjKUuFtQgLAgnaFoZsFa3YOTCmiEOQ7ZfLaIAtwREiOTLC05Vjd6wUz9EVQReVpE5aA_9J8xvJGSj8u8I1oF1mt1pTi16wLuCXTJbFCNvLauKK3_UUpy5I6p6_649rodt8lpVVSDWJgcjwrl-7MLiM" />
   <img alt="Star History Chart" src="https://api.star-history.com/chart?repos=Chendaqian/MagicCenterHub&type=date&legend=top-left&sealed_token=vOSx2QCsNSXYCVqkOtzjJyf6nSAkoZxEgSDBHPrjKUuFtQgLAgnaFoZsFa3YOTCmiEOQ7ZfLaIAtwREiOTLC05Vjd6wUz9EVQReVpE5aA_9J8xvJGSj8u8I1oF1mt1pTi16wLuCXTJbFCNvLauKK3_UUpy5I6p6_649rodt8lpVVSDWJgcjwrl-7MLiM" />
 </picture>
</a>

---
