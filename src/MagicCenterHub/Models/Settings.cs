namespace MagicCenterHub.Models;

/// <summary>
/// 应用配置模型
/// </summary>
public record Settings
{
    /// <summary>
    /// 窗口 X 坐标（-1 表示自动定位）
    /// </summary>
    public double WindowLeft { get; set; } = -1;

    /// <summary>
    /// 窗口 Y 坐标（-1 表示自动定位）
    /// </summary>
    public double WindowTop { get; set; } = -1;

    /// <summary>
    /// 窗口是否置顶
    /// </summary>
    public bool WindowTopMost { get; set; } = true;

    /// <summary>
    /// 在程序运行期间隐藏 Lenovo MagicBay HUD 的任务栏
    /// </summary>
    public bool HideHudTaskbar { get; set; } = true;

    /// <summary>
    /// 退出程序时是否恢复已隐藏的 HUD 任务栏
    /// </summary>
    public bool RestoreHudTaskbarOnExit { get; set; }

    /// <summary>
    /// 在程序运行期间阻止鼠标进入 HUD 副屏
    /// </summary>
    public bool BlockHudCursor { get; set; } = true;

    /// <summary>
    /// 小屏断开时进入托盘待机，重新连接后恢复
    /// </summary>
    public bool AutoStandbyOnHudDisconnect { get; set; } = true;

    /// <summary>
    /// 外观主题标识（System、Light 或各内置配色主题）
    /// </summary>
    public string Theme { get; set; } = "System";

    /// <summary>
    /// 是否隐藏主窗口左侧 LED 灯柱并关闭命名管道监听
    /// </summary>
    public bool HideLed { get; set; }

    /// <summary>
    /// 主窗口硬件监控区块排列顺序
    /// </summary>
    public List<string> PanelOrder { get; set; } = new()
    {
        "Cpu",
        "Gpu",
        "RamPower",
        "DiskNetwork"
    };

    /// <summary>
    /// CPU 温度上限（进度条满值，摄氏度）
    /// </summary>
    public double CpuMaxTempC { get; set; } = 100;

    /// <summary>
    /// GPU 温度上限（进度条满值，摄氏度）
    /// </summary>
    public double GpuMaxTempC { get; set; } = 95;

    /// <summary>
    /// 硬件采集间隔（毫秒）
    /// </summary>
    public int PollIntervalMs { get; set; } = 3000;

    /// <summary>
    /// 三档颜色阈值配置
    /// </summary>
    public ColorThresholds ColorThresholds { get; set; } = new();

    /// <summary>
    /// 窗口位置预设列表
    /// </summary>
    public List<WindowPositionPreset> PositionPresets { get; set; } = new();

    /// <summary>
    /// 默认 LED 灯效模式（启动时应用，空闲时恢复），对应 LedMode 枚举值 0-19
    /// </summary>
    public int DefaultLedMode { get; set; } = 17;

    /// <summary>
    /// LED 灯效空闲恢复时间（秒）。灯效改变后经过此时间自动恢复为 DefaultLedMode。0 表示不自动恢复
    /// </summary>
    public int LedIdleRestoreSeconds { get; set; } = 600;
}

/// <summary>
/// 三档颜色阈值配置
/// </summary>
public class ColorThresholds
{
    /// <summary>
    /// 使用率绿色阈值（低于此值为绿色）
    /// </summary>
    public double UsageGreen { get; set; } = 50;

    /// <summary>
    /// 使用率黄色阈值（低于此值为黄色，高于为红色）
    /// </summary>
    public double UsageYellow { get; set; } = 80;

    /// <summary>
    /// 温度绿色阈值（低于此值为绿色）
    /// </summary>
    public double TempGreen { get; set; } = 60;

    /// <summary>
    /// 温度黄色阈值（低于此值为黄色，高于为红色）
    /// </summary>
    public double TempYellow { get; set; } = 80;
}

/// <summary>
/// 窗口位置预设
/// </summary>
public class WindowPositionPreset
{
    /// <summary>
    /// 预设名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 窗口 X 坐标
    /// </summary>
    public double Left { get; set; }

    /// <summary>
    /// 窗口 Y 坐标
    /// </summary>
    public double Top { get; set; }
}