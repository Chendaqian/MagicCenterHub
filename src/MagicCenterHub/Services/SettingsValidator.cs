using MagicCenterHub.Models;

namespace MagicCenterHub.Services;

/// <summary>
/// 读取旧配置时按字段恢复默认值，保存前向用户报告无效输入
/// </summary>
internal static class SettingsValidator
{
    private static readonly string[] DefaultPanelOrder = ["Cpu", "Gpu", "RamPower", "DiskNetwork"];

    internal static Settings Normalize(Settings settings)
    {
        Settings defaults = new();
        settings.Theme = ThemeService.NormalizeThemeId(settings.Theme);
        settings.PanelOrder = NormalizePanelOrder(settings.PanelOrder);
        settings.PositionPresets ??= [];
        settings.PositionPresets.RemoveAll(p => p == null || string.IsNullOrWhiteSpace(p.Name) ||
            !ValidPosition(p.Left, p.Top));
        if (!ValidPosition(settings.WindowLeft, settings.WindowTop))
        {
            settings.WindowLeft = defaults.WindowLeft;
            settings.WindowTop = defaults.WindowTop;
        }
        if (settings.PollIntervalMs < 500)
            settings.PollIntervalMs = defaults.PollIntervalMs;
        if (!ValidMax(settings.CpuMaxTempC))
            settings.CpuMaxTempC = defaults.CpuMaxTempC;
        if (!ValidMax(settings.GpuMaxTempC))
            settings.GpuMaxTempC = defaults.GpuMaxTempC;
        if (settings.DefaultLedMode is < 0 or > 19)
            settings.DefaultLedMode = defaults.DefaultLedMode;
        if (settings.LedIdleRestoreSeconds < 0)
            settings.LedIdleRestoreSeconds = defaults.LedIdleRestoreSeconds;

        ColorThresholds colors = settings.ColorThresholds ??= new();
        if (!ValidPair(colors.UsageGreen, colors.UsageYellow) || colors.UsageYellow > 100)
        {
            colors.UsageGreen = defaults.ColorThresholds.UsageGreen;
            colors.UsageYellow = defaults.ColorThresholds.UsageYellow;
        }
        if (!ValidPair(colors.TempGreen, colors.TempYellow))
        {
            colors.TempGreen = defaults.ColorThresholds.TempGreen;
            colors.TempYellow = defaults.ColorThresholds.TempYellow;
        }

        return settings;
    }

    internal static string? GetError(Settings settings)
    {
        if (!ValidPosition(settings.WindowLeft, settings.WindowTop))
            return "窗口坐标必须是有效数字";
        if (settings.PollIntervalMs < 500)
            return "采集间隔至少为 500 毫秒";
        if (!ValidMax(settings.CpuMaxTempC) || !ValidMax(settings.GpuMaxTempC))
            return "CPU 和 GPU 温度上限必须大于 0";
        ColorThresholds? colors = settings.ColorThresholds;
        if (colors == null || !ValidPair(colors.UsageGreen, colors.UsageYellow) || colors.UsageYellow > 100)
            return "使用率阈值应满足 0 ≤ 绿色 < 黄色 ≤ 100";
        if (!ValidPair(colors.TempGreen, colors.TempYellow))
            return "温度阈值应满足 0 ≤ 绿色 < 黄色";
        if (settings.DefaultLedMode is < 0 or > 19)
            return "请选择有效的默认灯效";
        if (settings.LedIdleRestoreSeconds < 0)
            return "空闲恢复时间必须是非负整数";

        return null;
    }

    private static bool ValidPosition(double left, double top) =>
        left is >= int.MinValue and <= int.MaxValue && top is >= int.MinValue and <= int.MaxValue;

    private static bool ValidMax(double max) => double.IsFinite(max) && max > 0;

    private static bool ValidPair(double green, double yellow) =>
        green >= 0 && green < yellow && double.IsFinite(yellow);

    /// <summary>
    /// 规范化面板排序列表，确保包含且仅包含 4 个有效区块
    /// </summary>
    internal static List<string> NormalizePanelOrder(IEnumerable<string>? order)
    {
        List<string> normalized = new(DefaultPanelOrder.Length);
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        if (order != null)
        {
            foreach (string id in order)
            {
                string? canonical = Array.Find(DefaultPanelOrder,
                    item => string.Equals(item, id, StringComparison.OrdinalIgnoreCase));
                if (canonical != null && seen.Add(canonical))
                    normalized.Add(canonical);
            }
        }

        foreach (string id in DefaultPanelOrder)
        {
            if (seen.Add(id))
                normalized.Add(id);
        }

        return normalized;
    }
}