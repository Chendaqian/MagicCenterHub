# MagicCenterHub 🚦

<div align="center">
    <img width="300" height="236"  alt="PixPin_2026-06-13_19-40-09" src="https://github.com/user-attachments/assets/ff76e92f-a932-449c-ae15-31b27944fd02" />
</div>

Windows 桌面系统监控悬浮窗，实时显示硬件指标 + Claude Code hook LED 灯效指示。

[English](https://github.com/Chendaqian/MagicCenterHub/blob/master/README.md) · [User guide / Wiki](wiki/wiki.md)

[![.NET 8](https://img.shields.io/badge/.NET-8-blue)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-purple)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![Windows](https://img.shields.io/badge/Platform-Windows-0078d4)](https://www.microsoft.com/windows)
[![GitHub Release](https://img.shields.io/github/v/release/ChenDaqian/MagicCenterHub?label=Release)](https://github.com/ChenDaqian/MagicCenterHub/releases/latest)
[![Build Status](https://img.shields.io/github/actions/workflow/status/ChenDaqian/MagicCenterHub/publish.yml?label=Build)](https://github.com/ChenDaqian/MagicCenterHub/actions/workflows/publish.yml)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE.txt)
[![GitHub Stars](https://img.shields.io/github/stars/ChenDaqian/MagicCenterHub?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/stargazers)
[![GitHub Downloads](https://img.shields.io/github/downloads/ChenDaqian/MagicCenterHub/total?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/releases/latest)
[![GitHub Last Commit](https://img.shields.io/github/last-commit/ChenDaqian/MagicCenterHub?style=flat)](https://github.com/ChenDaqian/MagicCenterHub/commits/master)

## 功能特性

### 硬件监控
- **CPU** — 使用率、封装温度、当前最高核心频率
- **GPU** — 使用率、核心温度、核心频率
- **内存** — 已用/总量、使用率百分比
- **电池** — 功耗
- **磁盘** — 读取/写入速率
- **网络** — 上传/下载速率

### LED 灯效指示
三色 LED（红/黄/绿）实时反映 Claude Code 工具调用状态，支持 20 种灯效模式：

| 编号 | 模式 | 说明 |
|------|------|------|
| 0 | 全灭 | 三灯熄灭 |
| 1 | 同闪 | 三灯同频闪烁 |
| 2 | 绿闪 | 绿灯闪烁 |
| 3 | 红闪 | 红灯闪烁 |
| 4 | 黄闪 | 黄灯闪烁 |
| 5 | 绿亮 | 绿灯常亮 |
| 6 | 红亮 | 红灯常亮 |
| 7 | 黄亮 | 黄灯常亮 |
| 8 | 全亮 | 三灯常亮 |
| 9 | 警车 | 红绿交替 + 黄灯独立快闪 |
| 10 | 心跳 | 模拟心脏律动 |
| 11 | SOS | 摩尔斯求救码 |
| 12 | 呼吸 | 三色轮转呼吸灯 |
| 13 | 萤火虫 | 三灯独立混沌呼吸 |
| 14 | 心电 | ECG 波形模拟 |
| 15 | 跑马 | 三色追逐爆闪 |
| 16 | 爆闪 | 绿→黄→红依次爆闪 |
| 17 | 太极 | 阴阳消长呼吸 |
| 18 | HELLO | 摩尔斯码广播 |
| 19 | 雷达 | 扫描与锁定 |

### Hook 事件映射

| Claude Code 事件 | LED 模式 | 通知 |
|------------------|----------|------|
| PreToolUse | 2 - 绿闪 | — |
| UserPromptSubmit | 2 - 绿闪 | — |
| PermissionRequest | 4 - 黄闪 | — |
| PostToolUseFailure | 3 - 红闪 | — |
| Stop | 5 - 绿亮 | — |
| SessionStart | 17 - 太极 | — |
| SessionEnd | 17 - 太极 | — |
| Notification | — | BurntToast Windows 通知 |

> LED 映射在 [hooks/claude-code-settings-example.json](src/MagicCenterHub/hooks/claude-code-settings-example.json) 中配置，应用本身不硬编码事件映射。
> 通知事件通过 `Notification` hook 使用 BurntToast 弹出 Windows 通知。

## 技术栈

- **语言**：C# 12 (.NET 8, net8.0-windows)
- **UI**：WPF
- **硬件数据源**：[LibreHardwareMonitorLib，含 Panther Lake 核显温度补丁](tools/Intel358HMonitorTest/README.md)
- **序列化**：System.Text.Json

## 项目结构

```
src/MagicCenterHub/
├── App.xaml / App.xaml.cs              # 入口：单实例、托盘图标、开机自启
├── MainWindow.xaml / .cs               # 主窗口：1426x280 布局、LED 显隐
├── SettingsWindow.xaml / .cs           # 设置和 LED 测试
├── Utils/
│   ├── PercentToWidthConverter.cs      # 进度条百分比→宽度转换器
│   └── IconHelper.cs                   # 图标生成工具
├── Models/
│   ├── Settings.cs                     # 配置模型
│   ├── HardwareData.cs                 # 硬件数据模型
│   └── LedMode.cs                      # 20 种灯效枚举
├── Services/
│   ├── LedController.cs               # 灯效调度与空闲恢复
│   ├── WindowPlacement.cs             # 窗口定位与 DPI 转换
│   ├── TrayMenuService.cs             # 托盘菜单与图标
│   ├── SettingsValidator.cs           # 配置校验
│   ├── UpdateService.cs               # 版本检查
│   ├── SettingsService.cs              # JSON 配置持久化
│   ├── LibreHardwareProvider.cs        # LibreHardwareMonitor 传感器映射
│   ├── HardwareMonitorService.cs       # 后台定时采集与唤醒恢复
│   └── NamedPipeListenerService.cs     # 命名管道 hook 监听
├── Effects/
│   ├── ILedEffect.cs                   # 灯效接口
│   ├── LedEffects.cs                   # 20 种灯效实现
│   └── LedEffectFactory.cs             # 工厂模式创建灯效
├── ViewModels/
│   └── MainViewModel.cs                # 数据绑定 + 三档颜色
├── Resources/
│   ├── MagicCenterHub.ico              # 托盘图标
│   └── Claude.png                      # 通知图标
└── hooks/
    ├── send-hook.ps1                   # Hook 脚本：通过命名管道控制 LED
    ├── claude-code-settings-example.json  # Claude Code hooks 配置示例
    └── sound-test.ps1                  # 音效测试工具
```

## 配置

配置文件路径：`%AppData%\MagicCenterHub\settings.json`

| 字段 | 说明 | 默认值 |
|------|------|--------|
| WindowLeft | 窗口 X 坐标 | -1 |
| WindowTop | 窗口 Y 坐标 | -1 |
| WindowTopMost | 窗口置顶 | true |
| HideHudTaskbar | 隐藏小屏任务栏 | true |
| RestoreHudTaskbarOnExit | 退出时恢复任务栏 | false |
| BlockHudCursor | 禁止鼠标进入小屏 | true |
| AutoStandbyOnHudDisconnect | 小屏断开时待机 | true |
| Theme | 外观主题 | System |
| HideLed | 隐藏灯柱并关闭管道 | false |
| PanelOrder | 监控区块顺序 | Cpu, Gpu, RamPower, DiskNetwork |
| PollIntervalMs | 硬件采集间隔（毫秒） | 3000 |
| CpuMaxTempC | CPU 温度上限 | 100 |
| GpuMaxTempC | GPU 温度上限 | 95 |
| ColorThresholds.UsageGreen | 使用率绿色阈值 | 50 |
| ColorThresholds.UsageYellow | 使用率黄色阈值 | 80 |
| ColorThresholds.TempGreen | 温度绿色阈值 | 60 |
| ColorThresholds.TempYellow | 温度黄色阈值 | 80 |
| PositionPresets | 窗口位置预设列表 | [] |
| DefaultLedMode | 默认 LED 灯效模式（0-19，启动时应用，空闲时恢复） | 17 |
| LedIdleRestoreSeconds | LED 灯效空闲恢复时间（秒），0 表示不自动恢复 | 600 |

设置窗口包含“通用”“外观与布局”“窗口位置”“硬件监控”“LED 灯效”“关于”六个区域。LED 灯效测试位于“LED 灯效”设置下方。

## 前置要求

1. **[PawnIO](https://pawnio.eu/)** — 安装官方签名驱动，供 CPU 和核显温度采集使用。监控库已随程序提供。
2. **管理员权限** — 以管理员身份运行 MagicCenterHub。暂时读不到的指标显示 N/A。
3. **Lenovo MagicBay HUD** — 副屏小显示器，参见 [Lenovo MagicBay HUD](https://support.lenovo.com/us/zc/accessories/acc500406)

## 小屏待机与恢复

默认开启「跟随小屏自动待机」。未连接 Lenovo MagicBay HUD 时，程序保留托盘图标并暂停硬件采集和灯效。要在普通屏幕显示，请在托盘的「设置 → 通用」中关闭此项。坐标 `-1` 表示自动定位。

显示器变化和系统唤醒会触发检查，另有 15 秒兜底轮询。设置保存时保留上一份可读的 `settings.json.bak`，主文件损坏时自动读取备份。

## 验证

在 Windows 上运行 `dotnet test MagicCenterHub.sln -c Release`。测试使用独立管道和临时目录，无需连接小屏。

## 打包发布

在仓库根目录使用 PowerShell 7 执行。

```powershell
$ErrorActionPreference = 'Stop'
pwsh -File Scripts/Publish-Artifacts.ps1
```

脚本读取 `src/MagicCenterHub/MagicCenterHub.csproj` 中的版本号，在 `release/` 下生成两份不含 `.pdb` 的 Windows x64 制品目录和对应 ZIP 压缩包。解压或进入对应目录后运行 `MagicCenterHub.exe`。

- `MagicCenterHub-v<版本>-win-x64-self-contained` 内含 .NET 运行时。
- `MagicCenterHub-v<版本>-win-x64-framework` 需要安装 .NET 8 桌面运行时。

ZIP 文件名带版本号，包内顶层目录不带版本号（`MagicCenterHub-win-x64-self-contained` / `MagicCenterHub-win-x64-framework`），升级时覆盖解压到同一目录即可保持开机自启动路径有效。

本地打包会先关闭正在运行的 MagicCenterHub，完成后询问是否启动自包含版。如果应用以管理员身份运行，可以使用管理员 PowerShell 打包，也可以先从托盘退出应用。

发布到 GitHub 前，更新项目版本号，并在 [CHANGELOG.md](CHANGELOG.md) 中填写对应日期和版本说明。执行 `pwsh -File Scripts/Publish-Release.ps1 -WhatIf` 可预览发布文案和将要提交的文件。正式执行时，确认后脚本会统一提交所列改动，并一起推送当前分支和版本标签。已有同名标签会重建到本次发布提交。传入 `-CommitMessage` 可自定义提交说明。登录 GitHub CLI 后，可加 `-WaitForRelease` 等待 GitHub Actions 完成并核对 Release。GitHub Actions 会附上两份 ZIP 制品。

## 命名管道协议

将示例的 `C:/MagicCenterHub` 替换为解压目录或仓库的 `src/MagicCenterHub` 绝对路径，再把事件合并到现有 [Claude Code Hook 配置](https://code.claude.com/docs/en/hooks)。脚本使用 PowerShell 7。只有通知需要 BurntToast，`-Notification` 从标准输入读取 JSON 的 `message` 字段，不切换灯效。缺失、非整数或越界的灯效编号会被忽略。

- 管道名：`\\.\pipe\ClaudeCodeMagicCenterHub`
- 消息格式：`{"ledMode": N}`（N = 0-19，灯效模式编号）
- 测试命令：`pwsh -NoProfile -File src/MagicCenterHub/hooks/send-hook.ps1 -LedMode 2 -NoNotify`

> 事件到灯效编号的映射在 [hooks/claude-code-settings-example.json](src/MagicCenterHub/hooks/claude-code-settings-example.json) 中配置。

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
