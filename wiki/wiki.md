# MagicCenterHub 使用手册

MagicCenterHub 是一个 Windows 桌面监控悬浮窗，显示 CPU、GPU、内存、电池、磁盘和网络指标。左侧三色灯可随 Claude Code 等工具的 Hook 事件切换灯效。悬浮窗可放在 Lenovo MagicBay HUD 或普通显示器上。

[项目主页](../README.md) · [下载程序](https://github.com/Chendaqian/MagicCenterHub/releases) · [版本日志](../CHANGELOG.md) · [中文介绍](../README.zh-CN.md)

部分截图沿用 1.1.0 界面。截图中的硬件数值取自一次采样，位置预设使用示例数据。

## 下载与启动

从 [GitHub Releases](https://github.com/Chendaqian/MagicCenterHub/releases) 选择 Windows x64 压缩包，完整解压后运行 `MagicCenterHub.exe`。

| 发布包 | 适用情况 |
| --- | --- |
| `self-contained` | 内含 .NET 运行时，解压后可直接启动 |
| `framework` | 体积较小，需预先安装 .NET 8 Desktop Runtime |

当前版本启动时请求管理员权限。安装 [PawnIO](https://pawnio.eu/) 后，程序可通过自带的 LibreHardwareMonitor 读取受支持的 CPU 和核显温度。1.1.0 起，硬件采集已移除 HWiNFO64 共享内存依赖。

首次打开后，程序会在任务栏通知区域显示图标。未连接 HUD 时默认待机。使用普通显示器时，先从托盘打开「设置 → 通用」，关闭「跟随小屏自动待机」并应用。窗口找不到时，可在托盘菜单展开主窗口，再用「窗口位置 → Default」移回主屏中央。

## 悬浮窗与托盘

![MagicCenterHub 悬浮窗，显示三色灯、CPU、GPU、内存、电池、磁盘和网络](Images/main-window.png)

| 区域 | 显示内容 |
| --- | --- |
| CPU | 总使用率、封装温度、当前最高核心频率 |
| GPU | 使用率、核心温度、核心频率。识别到 Intel 核显时优先显示该核显 |
| RAM/POW | 内存已用量和占比、电池功耗 |
| Disk | 磁盘读取和写入速度 |
| Network | 网络上传和下载速度 |

温度及 GPU 核心频率可用时，左下角显示 `LHM`。其中部分指标缺失时显示「部分缺失」，读不到的单项显示 `N/A`。系统从睡眠唤醒后，程序会在下一轮采集时重新初始化传感器。

![MagicCenterHub 托盘右键菜单](Images/tray-menu.png)

| 操作 | 效果 |
| --- | --- |
| 双击托盘图标，或选择「显隐主窗口」 | 切换悬浮窗的显示状态 |
| 右键托盘图标或悬浮窗 | 打开菜单，可进入设置、调整位置、重启或退出 |
| 左键拖动悬浮窗 | 移动悬浮窗 |
| 悬浮窗获得焦点后按方向键 | 每次移动 1 个 WPF 逻辑单位，按住 Shift 时每次移动 10 个单位 |
| 关闭悬浮窗 | 隐藏至托盘，继续运行 |
| 托盘菜单选择「退出程序」 | 结束应用及硬件采集 |

## 通用设置

在托盘菜单中选择「设置」。窗口左侧可以切换「通用」「外观与布局」「窗口位置」「硬件监控」「LED 灯效」和「关于」。

![通用设置，包含开机自启动和窗口置顶](Images/settings-general.png)

- **开机自启动**在当前 Windows 用户下配置登录启动项。更换程序解压目录后，可在新版里重新保存此项。
- **窗口置顶**让监控悬浮窗保持在其他窗口上方。

| 按钮 | 行为 |
| --- | --- |
| 应用 | 保存设置并保持窗口打开 |
| 保存 | 保存设置后关闭窗口 |
| 恢复默认 | 确认后立即保存默认配置，并清空位置预设 |
| 关闭按钮或 Esc | 关闭设置窗口 |

## 外观与布局

点击主题可实时预览。关闭窗口时会撤销尚未保存的主题。拖动监控区块可调整排列，点击「应用」或「保存」后生效。

## 窗口位置与多显示器

程序启动时优先识别 Lenovo MagicBay HUD。未识别到 HUD 且已关闭自动待机时，使用已保存的坐标。未提供有效坐标时，选择尺寸最接近悬浮窗的屏幕。

![窗口坐标和两条示例位置预设](Images/settings-position.png)

- **窗口坐标**记录悬浮窗的位置。点击「读取当前位置」可将当前 X、Y 填入设置表单。
- **保存当前位置**把主窗口的位置存为命名预设。可拖动列表调整顺序，点击「跳转」或「删除」管理预设。
- **自动定位**按 HUD 或尺寸最接近的屏幕定位。**Default**将悬浮窗放到主显示器中央。
- **全屏**将窗口放大到当前显示器的工作区域。再次点击可恢复原来的尺寸与位置。

## 硬件监控设置

![硬件采集间隔、温度进度条上限和颜色阈值](Images/settings-hardware.png)

| 设置项 | 默认值 | 用途 |
| --- | --- | --- |
| 轮询间隔 | 3000 毫秒 | 控制后台采集频率，最短 500 毫秒 |
| CPU 温度进度条上限 | 100 °C | 设置 CPU 温度进度条满值 |
| GPU 温度进度条上限 | 95 °C | 设置 GPU 温度进度条满值 |
| 使用率阈值 | 50%、80% | 控制 CPU、GPU 和内存使用率配色 |
| 温度阈值 | 60 °C、80 °C | 控制 CPU 和 GPU 温度配色 |

低于绿色阈值显示绿色，从绿色阈值至黄色阈值以下显示黄色，达到黄色阈值显示粉红色。温度进度条上限和颜色阈值可分别调整。

## LED 灯效与 Hook

![默认灯效、空闲恢复时间及 20 种灯效预览](Images/settings-led.png)

启动时应用默认灯效 `17 太极`。其他灯效触发后，达到空闲时间会自动恢复默认灯效。空闲恢复时间默认 600 秒，设为 0 可关闭自动恢复。点击预览网格中的按钮，可立即在主窗口查看效果。

开启「隐藏 LED 灯柱」会停止动画和管道监听。隐藏主窗口到托盘时，只保留空闲恢复计时。小屏待机时暂停计时，恢复显示后继续。

要测试 Hook，请先启动 MagicCenterHub，再在仓库根目录用 PowerShell 7 发送一条灯效指令。

```powershell
$ErrorActionPreference = 'Stop'
& ./src/MagicCenterHub/hooks/send-hook.ps1 -LedMode 2 -NoNotify
```

`2` 对应绿闪。配置 Claude Code 的 Hook 时，把 [send-hook.ps1](../src/MagicCenterHub/hooks/send-hook.ps1) 的绝对路径加入对应事件的命令，并按需指定 `-LedMode`。例如提交提示时用 `2`，等待权限时用 `4`（黄闪），工具失败时用 `3`（红闪），完成时用 `5`（绿亮）。

[示例配置](../src/MagicCenterHub/hooks/claude-code-settings-example.json) 包含八个事件。替换脚本路径后合并到现有配置。通知使用 BurntToast，从标准输入读取消息，不改变灯效。

自定义集成可向命名管道 `\\.\pipe\ClaudeCodeMagicCenterHub` 写入一行 UTF-8 JSON。`ledMode` 的取值为 0 到 19。脚本加 `-EnableLog` 可在 `%TEMP%\magichook-debug.log` 查看发送结果。

```json
{"ledMode": 2}
```

## 关于与更新

![关于页，包含更新、项目信息、开源组件及声明](Images/settings-about.png)

「关于」页用于查看版本、打开 GitHub Releases、检查更新，以及查看各开源组件的链接。检查更新需要访问 GitHub。下载新版后，退出旧实例、解压新版并启动。配置保存在用户目录下，换解压目录时可继续使用。

## 配置与常见问题

配置文件位于 `%AppData%\MagicCenterHub\settings.json`。每次替换会保留上一份可读取的配置，文件名为 `settings.json.bak`。配置损坏时会尝试载入备份。备份或迁移时可先退出程序，再复制这个 JSON 文件。开机自启动单独保存在 Windows 用户启动项中。

配置读写、硬件采集和命名管道异常可在 `%LocalAppData%\MagicCenterHub\warnings.log` 查看。文件达到 512 KiB 后轮换，保留一份旧日志。

| 现象 | 排查 |
| --- | --- |
| 打不开框架依赖版 | 核对 .NET 8 Desktop Runtime 和 x64 架构，或使用自包含版 |
| CPU 或核显温度显示 `N/A` | 确认 PawnIO 已安装且应用具有管理员权限。358H 核显的采集细节见 [驱动与补丁说明](../tools/Intel358HMonitorTest/README.md) |
| 悬浮窗跑到副屏外 | 右键托盘图标，在「窗口位置」中选择 `Default` 回到主屏，或选择已有预设 |
| Hook 执行后灯效没有变化 | 确认程序在运行、灯柱已开启、脚本路径有效，并用 `-NoNotify` 单独验证灯效；需要时查看 Hook 的本地日志 |

## 从源码打包

在仓库根目录用 PowerShell 7 运行 [Publish-Artifacts.ps1](../Scripts/Publish-Artifacts.ps1)。输出位于 `release/`，包括按项目版本命名的自包含与框架依赖两个目录。

```powershell
$ErrorActionPreference = 'Stop'
& ./Scripts/Publish-Artifacts.ps1
```

脚本从仓库里的 [本地 NuGet 源](../tools/Intel358HMonitorTest/packages/) 还原改版 LibreHardwareMonitor。交互式打包会先关闭已运行的 MagicCenterHub，成功后询问是否启动新版自包含程序。GitHub 发布按 `.csproj` 版本读取 [更新日志](../CHANGELOG.md)，具体步骤见 [README](../README.md#build-and-release)。
