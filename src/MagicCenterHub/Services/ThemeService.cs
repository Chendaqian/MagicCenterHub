using MagicCenterHub.Models;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;

namespace MagicCenterHub.Services;

/// <summary>
/// 管理统一的外观主题与配色切换
/// </summary>
public static class ThemeService
{
    /// <summary>
    /// 跟随系统主题标识
    /// </summary>
    public const string SystemThemeId = "System";

    /// <summary>
    /// 浅色主题标识
    /// </summary>
    public const string LightThemeId = "Light";

    /// <summary>
    /// 默认深色主题标识
    /// </summary>
    public const string DefaultDarkThemeId = "DefaultDark";

    private static readonly ThemePalette LightPalette = CreatePalette(
        false, "#EEF2F6", "#FFFFFF", "#F6F8FB", "#D0D9E2",
        "#1A222C", "#52606E", "#7B8794", "#DCE3EB",
        "#0E8A8A", "#0B7272", "#FFFFFF",
        "#1F8A4C", "#C77700", "#CC2E43", "#0D8A7B",
        "#F3F6F9", "#FFFFFF", "#D8E0E8", "#B8C4D0", "#EAF0F5", "#DDF2F2", "#0969DA");

    private static readonly ThemePalette DefaultDarkPalette = CreatePalette(
        true, "#171A20", "#20242C", "#272C35", "#38424D",
        "#F2F5F7", "#A9B4BF", "#71808D", "#303740",
        "#7DD4D4", "#9AE8E1", "#102727",
        "#6FCF6F", "#F0A840", "#E04050", "#50D0C0",
        "#13161A", "#1C2128", "#343D49", "#4C5867", "#29323D", "#253E40", "#78C4FF");

    private static readonly IReadOnlyList<ThemeOption> OptionList = BuildOptions();
    private static readonly Dictionary<string, ThemeOption> OptionMap = BuildOptionMap(OptionList);

    private static string _currentThemeId = SystemThemeId;
    private static ThemePalette _currentPalette = DefaultDarkPalette;
    private static bool _trackingSystemTheme;

    /// <summary>
    /// 主题应用完成后触发
    /// </summary>
    public static event Action<ThemePalette>? ThemeChanged;

    /// <summary>
    /// 所有内置外观主题选项
    /// </summary>
    public static IReadOnlyList<ThemeOption> Options => OptionList;

    /// <summary>
    /// 当前生效色板
    /// </summary>
    public static ThemePalette CurrentPalette => _currentPalette;

    /// <summary>
    /// 应用指定外观主题
    /// </summary>
    public static void Apply(string? themeId)
    {
        _currentThemeId = NormalizeThemeId(themeId);
        ThemePalette palette = ResolvePalette(_currentThemeId);
        ApplyPalette(palette);
    }

    /// <summary>
    /// 规范化主题标识
    /// </summary>
    public static string NormalizeThemeId(string? themeId)
    {
        if (!string.IsNullOrWhiteSpace(themeId) && OptionMap.TryGetValue(themeId, out ThemeOption? option))
            return option.Id;

        return SystemThemeId;
    }

    /// <summary>
    /// 获取指定主题标识对应的实际色板
    /// </summary>
    public static ThemePalette ResolvePalette(string? themeId)
    {
        string normalized = NormalizeThemeId(themeId);
        if (normalized == SystemThemeId)
        {
            return IsSystemDarkMode()
                ? DefaultDarkPalette
                : LightPalette;
        }

        return OptionMap[normalized].Palette;
    }

    /// <summary>
    /// 开始监听 Windows 系统深浅色切换
    /// </summary>
    public static void StartSystemThemeTracking()
    {
        if (_trackingSystemTheme)
            return;

        _trackingSystemTheme = true;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    /// <summary>
    /// 停止监听 Windows 系统深浅色切换
    /// </summary>
    public static void StopSystemThemeTracking()
    {
        if (!_trackingSystemTheme)
            return;

        _trackingSystemTheme = false;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }

    /// <summary>
    /// 检测 Windows 应用主题是否为深色模式
    /// </summary>
    public static bool IsSystemDarkMode()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme");

            return value is int intValue && intValue == 0;
        }
        catch
        {
            return true;
        }
    }

    private static void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (_currentThemeId != SystemThemeId)
            return;

        Application? app = Application.Current;
        if (app == null)
            return;

        _ = app.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_currentThemeId == SystemThemeId)
                Apply(_currentThemeId);
        }));
    }

    private static void ApplyPalette(ThemePalette palette)
    {
        _currentPalette = palette;
        ResourceDictionary? resources = Application.Current?.Resources;
        if (resources != null)
        {
            // 主窗口资源
            SetBrush(resources, "WindowSurface", palette.WindowSurface);
            SetBrush(resources, "PanelSurface", palette.PanelSurface);
            SetBrush(resources, "PanelSurfaceAlt", palette.PanelSurfaceAlt);
            SetBrush(resources, "PanelBorder", palette.PanelBorder);
            SetBrush(resources, "TextPrimary", palette.TextPrimary);
            SetBrush(resources, "TextSecondary", palette.TextSecondary);
            SetBrush(resources, "TextMuted", palette.TextMuted);
            SetBrush(resources, "TrackSurface", palette.TrackSurface);
            SetBrush(resources, "Accent", palette.Accent);
            SetBrush(resources, "Healthy", palette.Healthy);
            SetBrush(resources, "Warning", palette.Warning);
            SetBrush(resources, "Critical", palette.Critical);
            SetBrush(resources, "NetDownBrush", palette.NetDown);

            // 设置窗口资源
            SetBrush(resources, "SettingsCanvas", palette.SettingsCanvas);
            SetBrush(resources, "SettingsSurface", palette.SettingsSurface);
            SetBrush(resources, "SettingsLine", palette.SettingsLine);
            SetBrush(resources, "SettingsInputLine", palette.SettingsInputLine);
            SetBrush(resources, "SettingsText", palette.TextPrimary);
            SetBrush(resources, "SettingsMuted", palette.TextSecondary);
            SetBrush(resources, "SettingsAccent", palette.Accent);
            SetBrush(resources, "SettingsAccentHover", palette.AccentHover);
            SetBrush(resources, "SettingsSelected", palette.SettingsSelected);
            SetBrush(resources, "SettingsHover", palette.SettingsHover);
            SetBrush(resources, "SettingsSuccess", palette.Healthy);
            SetBrush(resources, "SettingsError", palette.Critical);
            SetBrush(resources, "SettingsNotice", palette.Warning);
            SetBrush(resources, "SettingsOnAccent", palette.OnAccent);
            SetBrush(resources, "SettingsLink", palette.Link);
            SetBrush(resources, "SettingsDeclarationBadgeSurface", palette.DeclarationBadgeSurface);

            // 托盘菜单资源
            SetBrush(resources, "TrayMenuSurface", palette.SettingsSurface);
            SetBrush(resources, "TrayMenuBorder", palette.SettingsLine);
            SetBrush(resources, "TrayMenuHover", palette.SettingsHover);
            SetBrush(resources, "TrayMenuSeparator", palette.SettingsLine);
            SetBrush(resources, "TrayMenuText", palette.TextPrimary);
            SetBrush(resources, "TrayMenuMuted", palette.TextSecondary);
        }

        ThemeChanged?.Invoke(palette);
    }

    private static void SetBrush(ResourceDictionary resources, string key, Color color)
    {
        SolidColorBrush brush = new(color);
        brush.Freeze();
        resources[key] = brush;
    }

    private static Dictionary<string, ThemeOption> BuildOptionMap(IReadOnlyList<ThemeOption> options)
    {
        Dictionary<string, ThemeOption> map = new(options.Count, StringComparer.OrdinalIgnoreCase);
        foreach (ThemeOption option in options)
            map[option.Id] = option;

        return map;
    }

    private static Color Parse(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    private static ThemePalette CreatePalette(
        bool isDark,
        string windowSurface,
        string panelSurface,
        string panelSurfaceAlt,
        string panelBorder,
        string textPrimary,
        string textSecondary,
        string textMuted,
        string trackSurface,
        string accent,
        string accentHover,
        string onAccent,
        string healthy,
        string warning,
        string critical,
        string netDown,
        string settingsCanvas,
        string settingsSurface,
        string settingsLine,
        string settingsInputLine,
        string settingsHover,
        string settingsSelected,
        string link)
    {
        return new ThemePalette
        {
            IsDark = isDark,
            WindowSurface = Parse(windowSurface),
            PanelSurface = Parse(panelSurface),
            PanelSurfaceAlt = Parse(panelSurfaceAlt),
            PanelBorder = Parse(panelBorder),
            TextPrimary = Parse(textPrimary),
            TextSecondary = Parse(textSecondary),
            TextMuted = Parse(textMuted),
            TrackSurface = Parse(trackSurface),
            Accent = Parse(accent),
            AccentHover = Parse(accentHover),
            OnAccent = Parse(onAccent),
            Healthy = Parse(healthy),
            Warning = Parse(warning),
            Critical = Parse(critical),
            NetDown = Parse(netDown),
            SettingsCanvas = Parse(settingsCanvas),
            SettingsSurface = Parse(settingsSurface),
            SettingsLine = Parse(settingsLine),
            SettingsInputLine = Parse(settingsInputLine),
            SettingsHover = Parse(settingsHover),
            SettingsSelected = Parse(settingsSelected),
            Link = Parse(link),
            DeclarationBadgeSurface = isDark
                ? Colors.Transparent
                : Parse("#232A34")
        };
    }

    private static IReadOnlyList<ThemeOption> BuildOptions()
    {
        return new List<ThemeOption>(14)
        {
            new()
            {
                Id = SystemThemeId,
                DisplayName = "跟随系统",
                IsFollowSystem = true,
                Palette = DefaultDarkPalette
            },
            new()
            {
                Id = LightThemeId,
                DisplayName = "浅色",
                Palette = LightPalette
            },
            new()
            {
                Id = DefaultDarkThemeId,
                DisplayName = "Default Dark",
                Palette = DefaultDarkPalette
            },
            new()
            {
                Id = "LegacyDark",
                DisplayName = "Legacy Dark",
                Palette = CreatePalette(
                    true, "#121214", "#1B1B1E", "#232327", "#34343A",
                    "#EAEAEA", "#A8A8B0", "#75757E", "#2E2E34",
                    "#62C6C6", "#82D8D8", "#102020",
                    "#66CC66", "#E6A23C", "#E0485A", "#4EC9B0",
                    "#111113", "#1A1A1D", "#303036", "#484852", "#26262B", "#1F3436", "#6CB6FF")
            },
            new()
            {
                Id = "Catppuccin",
                DisplayName = "Catppuccin",
                Palette = CreatePalette(
                    true, "#1E1E2E", "#24273A", "#313244", "#45475A",
                    "#CDD6F4", "#A6ADC8", "#7F849C", "#313244",
                    "#89B4FA", "#B4BEFE", "#11111B",
                    "#A6E3A1", "#F9E2AF", "#F38BA8", "#94E2D5",
                    "#181825", "#1E1E2E", "#313244", "#45475A", "#313244", "#2B3654", "#89B4FA")
            },
            new()
            {
                Id = "Dracula",
                DisplayName = "Dracula",
                Palette = CreatePalette(
                    true, "#21222C", "#282A36", "#313444", "#44475A",
                    "#F8F8F2", "#B8C0D8", "#6272A4", "#3B3E52",
                    "#BD93F9", "#D1B3FF", "#1E1F29",
                    "#50FA7B", "#FFB86C", "#FF5555", "#8BE9FD",
                    "#1D1E26", "#282A36", "#44475A", "#5A5F7A", "#343746", "#3D3254", "#8BE9FD")
            },
            new()
            {
                Id = "Everforest",
                DisplayName = "Everforest",
                Palette = CreatePalette(
                    true, "#272E33", "#2E383C", "#374145", "#495156",
                    "#D3C6AA", "#9DA9A0", "#7A8478", "#3C4841",
                    "#A7C080", "#BED698", "#1E2326",
                    "#A7C080", "#DBBC7F", "#E67E80", "#83C092",
                    "#232A2E", "#2D353B", "#475258", "#56635F", "#343F44", "#3B4A3D", "#7FBBB3")
            },
            new()
            {
                Id = "GruvboxMaterial",
                DisplayName = "Gruvbox Material",
                Palette = CreatePalette(
                    true, "#1D2021", "#282828", "#32302F", "#504945",
                    "#D4BE98", "#A89984", "#7C6F64", "#3C3836",
                    "#D8A657", "#E6BA73", "#1D2021",
                    "#A9B665", "#E78A4E", "#EA6962", "#89B482",
                    "#1B1D1E", "#282828", "#45403D", "#5A524C", "#353230", "#45392B", "#7DAEA3")
            },
            new()
            {
                Id = "Monokai",
                DisplayName = "Monokai",
                Palette = CreatePalette(
                    true, "#1E1F1C", "#272822", "#30312A", "#49483E",
                    "#F8F8F2", "#B5B5A6", "#75715E", "#3E3D32",
                    "#A6E22E", "#C0F25C", "#1E1F1C",
                    "#A6E22E", "#FD971F", "#F92672", "#66D9EF",
                    "#1B1C18", "#272822", "#434238", "#5B5A4D", "#34352D", "#3B4227", "#66D9EF")
            },
            new()
            {
                Id = "Nord",
                DisplayName = "Nord",
                Palette = CreatePalette(
                    true, "#242933", "#2E3440", "#3B4252", "#4C566A",
                    "#ECEFF4", "#B8C2D1", "#7F8B9E", "#434C5E",
                    "#88C0D0", "#9FD2E0", "#1E232B",
                    "#A3BE8C", "#EBCB8B", "#BF616A", "#8FBCBB",
                    "#20252E", "#2E3440", "#434C5E", "#566178", "#3B4252", "#334754", "#88C0D0")
            },
            new()
            {
                Id = "OneDarkPro",
                DisplayName = "One Dark Pro",
                Palette = CreatePalette(
                    true, "#21252B", "#282C34", "#2F343E", "#3E4451",
                    "#ABB2BF", "#8B93A3", "#5C6370", "#3A3F4B",
                    "#61AFEF", "#82C2F7", "#1B1F24",
                    "#98C379", "#E5C07B", "#E06C75", "#56B6C2",
                    "#1D2026", "#282C34", "#3B404C", "#4F5666", "#323842", "#273B4F", "#61AFEF")
            },
            new()
            {
                Id = "TokyoNight",
                DisplayName = "Tokyo Night",
                Palette = CreatePalette(
                    true, "#16161E", "#1A1B26", "#24283B", "#3B4261",
                    "#C0CAF5", "#9AA5CE", "#636DA6", "#292E42",
                    "#7AA2F7", "#9AB9FF", "#15161E",
                    "#9ECE6A", "#E0AF68", "#F7768E", "#7DCFFF",
                    "#13141C", "#1A1B26", "#2F3549", "#444C69", "#24283B", "#263354", "#7DCFFF")
            },
            new()
            {
                Id = "SolarizedDark",
                DisplayName = "Solarized Dark",
                Palette = CreatePalette(
                    true, "#00212B", "#002B36", "#073642", "#204C58",
                    "#93A1A1", "#839496", "#586E75", "#0E424F",
                    "#2AA198", "#3FC0B6", "#00212B",
                    "#859900", "#B58900", "#DC322F", "#268BD2",
                    "#001E26", "#073642", "#1B4B57", "#2F616E", "#0E4250", "#0E4E52", "#268BD2")
            },
            new()
            {
                Id = "Vesper",
                DisplayName = "Vesper",
                Palette = CreatePalette(
                    true, "#101010", "#161616", "#1E1E1E", "#2E2E2E",
                    "#F2F2F2", "#A0A0A0", "#6B6B6B", "#262626",
                    "#FFC799", "#FFD8B8", "#101010",
                    "#99FFE4", "#FFC799", "#FF8080", "#99FFE4",
                    "#0C0C0C", "#161616", "#2A2A2A", "#3F3F3F", "#222222", "#33281E", "#FFC799")
            }
        };
    }
}
