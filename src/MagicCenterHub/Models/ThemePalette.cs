using System.Windows.Media;

namespace MagicCenterHub.Models;

/// <summary>
/// 完整界面主题色板
/// </summary>
public sealed class ThemePalette
{
    /// <summary>
    /// 是否为深色主题
    /// </summary>
    public bool IsDark { get; init; }

    /// <summary>
    /// 主窗口外框背景色
    /// </summary>
    public Color WindowSurface { get; init; }

    /// <summary>
    /// 主窗口监控卡片背景色
    /// </summary>
    public Color PanelSurface { get; init; }

    /// <summary>
    /// 主窗口次级子面板背景色
    /// </summary>
    public Color PanelSurfaceAlt { get; init; }

    /// <summary>
    /// 主窗口边框色
    /// </summary>
    public Color PanelBorder { get; init; }

    /// <summary>
    /// 主文本色
    /// </summary>
    public Color TextPrimary { get; init; }

    /// <summary>
    /// 次级文本色
    /// </summary>
    public Color TextSecondary { get; init; }

    /// <summary>
    /// 弱文本色
    /// </summary>
    public Color TextMuted { get; init; }

    /// <summary>
    /// 进度条底槽背景色
    /// </summary>
    public Color TrackSurface { get; init; }

    /// <summary>
    /// 主题强调色
    /// </summary>
    public Color Accent { get; init; }

    /// <summary>
    /// 强调色悬停态
    /// </summary>
    public Color AccentHover { get; init; }

    /// <summary>
    /// 强调色按钮前景色
    /// </summary>
    public Color OnAccent { get; init; }

    /// <summary>
    /// 健康状态色（低负载文字与柱形图）
    /// </summary>
    public Color Healthy { get; init; }

    /// <summary>
    /// 警告状态色（中负载文字与柱形图）
    /// </summary>
    public Color Warning { get; init; }

    /// <summary>
    /// 危险状态色（高负载文字与柱形图）
    /// </summary>
    public Color Critical { get; init; }

    /// <summary>
    /// 网络下载数值色
    /// </summary>
    public Color NetDown { get; init; }

    /// <summary>
    /// 设置窗口画布底色
    /// </summary>
    public Color SettingsCanvas { get; init; }

    /// <summary>
    /// 设置窗口卡片与侧栏底色
    /// </summary>
    public Color SettingsSurface { get; init; }

    /// <summary>
    /// 设置窗口分隔线与边框色
    /// </summary>
    public Color SettingsLine { get; init; }

    /// <summary>
    /// 设置窗口输入框边框色
    /// </summary>
    public Color SettingsInputLine { get; init; }

    /// <summary>
    /// 设置窗口悬停态背景色
    /// </summary>
    public Color SettingsHover { get; init; }

    /// <summary>
    /// 设置窗口选中态背景色
    /// </summary>
    public Color SettingsSelected { get; init; }

    /// <summary>
    /// 链接文本色
    /// </summary>
    public Color Link { get; init; }

    /// <summary>
    /// 浅色主题下用于承载白色反色声明徽章的容器底色
    /// </summary>
    public Color DeclarationBadgeSurface { get; init; }
}

/// <summary>
/// 主题选项定义
/// </summary>
public sealed class ThemeOption
{
    /// <summary>
    /// 持久化标识
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// 界面显示名称
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 是否为跟随系统模式
    /// </summary>
    public bool IsFollowSystem { get; init; }

    /// <summary>
    /// 主题色板（跟随系统项使用当前系统解析色板展示预览）
    /// </summary>
    public ThemePalette Palette { get; init; } = new();
}
