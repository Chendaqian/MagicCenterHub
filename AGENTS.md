# CLAUDE.md - MagicCenterHub

## 项目简介

Windows 桌面系统监控悬浮窗，实时显示硬件指标 + Claude Code hook LED 灯效指示。

## 技术栈

- 语言：C# (.NET 8, net8.0-windows)
- UI 框架：WPF
- 硬件数据源：LibreHardwareMonitorLib（随应用提供）
- 传感器驱动：PawnIO（CPU 与 Intel 核显温度）
- 序列化：System.Text.Json
- 配置路径：`%AppData%\MagicCenterHub\settings.json`

## 配置模型 (Settings)

| 字段 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| WindowLeft | double | -1 | 窗口 X 坐标 |
| WindowTop | double | -1 | 窗口 Y 坐标 |
| WindowTopMost | bool | true | 窗口置顶 |
| HideHudTaskbar | bool | true | 隐藏小屏任务栏 |
| RestoreHudTaskbarOnExit | bool | false | 退出时恢复任务栏 |
| BlockHudCursor | bool | true | 禁止鼠标进入小屏 |
| AutoStandbyOnHudDisconnect | bool | true | 小屏断开时自动待机 |
| HideLed | bool | false | 隐藏灯柱并关闭管道 |
| Theme | string | System | 外观主题 |
| PanelOrder | list | Cpu, Gpu, RamPower, DiskNetwork | 监控区块顺序 |
| CpuMaxTempC | double | 100 | CPU 温度上限（进度条满值） |
| GpuMaxTempC | double | 95 | GPU 温度上限（进度条满值） |
| PollIntervalMs | int | 3000 | 硬件采集间隔（毫秒） |
| ColorThresholds | object | 见下 | 三档颜色阈值 |
| PositionPresets | list | [] | 窗口位置预设 |
| DefaultLedMode | int | 17 | 默认 LED 灯效模式（启动时应用，空闲时恢复） |
| LedIdleRestoreSeconds | int | 600 | LED 灯效空闲恢复时间（秒），0 表示不自动恢复 |

### ColorThresholds

| 字段 | 默认值 | 说明 |
|------|--------|------|
| UsageGreen | 50 | 使用率绿色阈值 |
| UsageYellow | 80 | 使用率黄色阈值 |
| TempGreen | 60 | 温度绿色阈值 |
| TempYellow | 80 | 温度黄色阈值 |

## 项目结构

```
src/MagicCenterHub/
├── App.xaml / App.xaml.cs              # 入口：单实例、托盘图标、开机自启
├── MainWindow.xaml / .cs               # 主窗口：1426x280 布局、LED 显隐
├── SettingsWindow.xaml / .cs           # 设置界面（配置、LED 灯效测试）
├── Utils/
│   ├── PercentToWidthConverter.cs      # 进度条百分比→宽度转换器
│   └── IconHelper.cs                   # 图标加载辅助（多尺寸 ICO 支持）
├── Models/
│   ├── Settings.cs                     # 配置模型（窗口位置、阈值、硬件参数）
│   ├── HardwareData.cs                 # 硬件数据模型（带 Valid 标记）
│   └── LedMode.cs                      # 20 种灯效枚举 (0-19)
├── Services/
│   ├── LedController.cs               # 灯效调度与空闲恢复
│   ├── WindowPlacement.cs             # 窗口定位和 DPI 转换
│   ├── TrayMenuService.cs             # 托盘菜单与图标
│   ├── SettingsValidator.cs           # 配置校验
│   ├── UpdateService.cs               # 版本检查
│   ├── SettingsService.cs              # JSON 配置持久化（%AppData%）
│   ├── LibreHardwareProvider.cs        # LibreHardwareMonitor 传感器读取器
│   ├── HardwareMonitorService.cs       # 后台串行采集 + 唤醒后重新初始化
│   └── NamedPipeListenerService.cs     # 命名管道 hook 监听
├── Effects/
│   ├── ILedEffect.cs                   # 灯效接口（LedColor 结构体）
│   ├── LedEffects.cs                   # 20 种灯效实现（每种一个类）
│   └── LedEffectFactory.cs             # 工厂模式创建灯效实例
├── ViewModels/
│   └── MainViewModel.cs                # 数据绑定 + 三档颜色 + hook 事件映射
└── Resources/
    └── MagicCenterHub.ico              # 托盘图标（16/32/48/256 多尺寸）
```

## 核心架构

### 硬件数据流

```
LibreHardwareMonitorLib → LibreHardwareProvider.Read() → HardwareData
  → HardwareMonitorService (默认 3s 定时) → MainViewModel.UpdateHardwareData()
  → WPF DataBinding → UI 刷新
```

### LED 灯效数据流

```
命名管道 / Hook 事件 → MainViewModel.HandleHookMessage()
  → LedController.SetMode() → LedEffectFactory.Create()
  → DispatcherTimer + Stopwatch → ILedEffect.Update(elapsedMs)
  → LedColor {Green, Red, Yellow} → WPF DataBinding → Ellipse.Fill
```

### 命名管道协议
- 管道名：`\\.\pipe\ClaudeCodeMagicCenterHub`
- 消息格式：`{"ledMode": 17}`
- `ledMode`：灯效编号 0-19（必填）
- 通知由 Claude Code 的 `Notification` hook 通过 BurntToast 直接弹出，不经过管道

## 关键设计决策

- **LibreHardwareMonitor**：通过 `MagicCenterHub.LibreHardwareMonitorLib` 读取 CPU、GPU、内存、电池、磁盘和网络传感器，按 `SensorType` + 传感器名称匹配指标；Intel CPU 与核显温度依赖 PawnIO 驱动和管理员权限，系统从睡眠唤醒后重建 `Computer`
- **LED 灯效**：静态灯效只更新一次，闪烁按边界更新，渐变目标 30 FPS，托盘隐藏时保留空闲计时
- **三档颜色**：绿(#6FCF6F) → 琥珀(#F0A840) → 粉(#F06080)，阈值可配置
- **黄灯**：参与灯效模式（模式 1/4/7/8/9/12/13/14/15/16/17/18/19），不独立控制
- **窗口**：无边框置顶、拖动移动、关闭最小化到托盘、位置记忆
