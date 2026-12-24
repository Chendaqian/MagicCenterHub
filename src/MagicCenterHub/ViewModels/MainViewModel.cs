using MagicCenterHub.Effects;
using MagicCenterHub.Models;
using MagicCenterHub.Services;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;

namespace MagicCenterHub.ViewModels;

/// <summary>
/// 主窗口 ViewModel，负责硬件数据绑定、LED 灯效控制、hook 消息处理
/// </summary>
public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, PropertyChangedEventArgs> PropertyChangedArgs = new();

    private readonly Settings _settings;
    private Brush _healthyBrush;
    private Brush _warningBrush;
    private Brush _criticalBrush;
    private Brush _mutedBrush;
    private bool _hasHardwareData;
    private HardwareData _hwData = new();
    private LedMode _currentLedMode = LedMode.BothOff;
    private ILedEffect _ledEffect;
    private DateTime _ledStartTime = DateTime.Now;
    private DispatcherTimer? _ledIdleTimer;
    private DateTime? _ledPausedAt;
    private bool _resumeIdleTimer;

    // LED 颜色
    private Color _ledGreen = Colors.Black;

    private Color _ledRed = Colors.Black;
    private Color _ledYellow = Colors.Black;

    // CPU
    private string _cpuUsageText = "N/A";

    private string _cpuFreqText = "N/A";
    private string _cpuTempText = "N/A";
    private double _cpuUsagePercent;
    private double _cpuTempPercent;
    private Brush _cpuUsageColor = Brushes.Transparent;
    private Brush _cpuTempColor = Brushes.Transparent;
    private Brush _cpuUsageBarColor = Brushes.Transparent;
    private Brush _cpuTempBarColor = Brushes.Transparent;

    // GPU
    private string _gpuUsageText = "N/A";

    private string _gpuFreqText = "N/A";
    private string _gpuTempText = "N/A";
    private double _gpuUsagePercent;
    private double _gpuTempPercent;
    private Brush _gpuUsageColor = Brushes.Transparent;
    private Brush _gpuTempColor = Brushes.Transparent;
    private Brush _gpuUsageBarColor = Brushes.Transparent;
    private Brush _gpuTempBarColor = Brushes.Transparent;

    // 主机
    private string _memoryText = "N/A";

    private string _batteryText = "N/A";
    private double _memoryPercent;
    private double _batteryPercent;
    private Brush _memoryColor = Brushes.Transparent;
    private Brush _batteryColor = Brushes.Transparent;
    private Brush _memoryBarColor = Brushes.Transparent;
    private Brush _batteryBarColor = Brushes.Transparent;

    // 磁盘
    private string _diskReadText = "N/A";

    private string _diskWriteText = "N/A";

    // 网络
    private string _netUpText = "N/A";

    private string _netDownText = "N/A";

    // 采集状态
    private string _monitorStatusText = "采集中";

    private Brush _monitorStatusColor = Brushes.Transparent;

    /// <summary>
    /// 属性变化事件
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 初始化 ViewModel
    /// </summary>
    public MainViewModel(Settings settings)
    {
        _settings = settings;

        ThemePalette palette = ThemeService.CurrentPalette;
        _healthyBrush = CreateFrozenBrush(palette.Healthy);
        _warningBrush = CreateFrozenBrush(palette.Warning);
        _criticalBrush = CreateFrozenBrush(palette.Critical);
        _mutedBrush = CreateFrozenBrush(palette.TextMuted);
        ResetDefaultBrushes();

        ThemeService.ThemeChanged += OnThemeChanged;

        // 应用默认灯效
        LedMode defaultMode = (LedMode)settings.DefaultLedMode;
        if (settings.DefaultLedMode >= 0 && settings.DefaultLedMode <= 19)
        {
            _currentLedMode = defaultMode;
        }
        _ledEffect = LedEffectFactory.Create(_currentLedMode);

        // 初始化空闲恢复定时器
        _ledIdleTimer = new DispatcherTimer();
        _ledIdleTimer.Tick += OnLedIdleTimeout;
    }

    private void OnThemeChanged(ThemePalette palette)
    {
        _healthyBrush = CreateFrozenBrush(palette.Healthy);
        _warningBrush = CreateFrozenBrush(palette.Warning);
        _criticalBrush = CreateFrozenBrush(palette.Critical);
        _mutedBrush = CreateFrozenBrush(palette.TextMuted);

        if (_hasHardwareData)
            UpdateHardwareData(_hwData);
        else
            ResetDefaultBrushes();
    }

    private void ResetDefaultBrushes()
    {
        CpuUsageColor = _healthyBrush;
        CpuTempColor = _healthyBrush;
        CpuUsageBarColor = _healthyBrush;
        CpuTempBarColor = _healthyBrush;
        GpuUsageColor = _healthyBrush;
        GpuTempColor = _healthyBrush;
        GpuUsageBarColor = _healthyBrush;
        GpuTempBarColor = _healthyBrush;
        MemoryColor = _healthyBrush;
        BatteryColor = _healthyBrush;
        MemoryBarColor = _healthyBrush;
        BatteryBarColor = _healthyBrush;
        MonitorStatusColor = _warningBrush;
    }

    /// <summary>
    /// 更新硬件数据并刷新所有绑定属性
    /// </summary>
    public void UpdateHardwareData(HardwareData data)
    {
        _hwData = data;
        _hasHardwareData = true;
        bool ready = data.CpuTempValid && data.GpuTempValid && data.GpuFreqValid;
        MonitorStatusText = ready ? "LHM" : "部分缺失";
        MonitorStatusColor = ready ? _healthyBrush : _warningBrush;

        if (data.CpuUsageValid) // CPU
        {
            CpuUsageText = $"{data.CpuUsage:F1}%";
            CpuUsagePercent = data.CpuUsage;
            CpuUsageColor = GetBrushForValue(data.CpuUsage, _settings.ColorThresholds.UsageGreen, _settings.ColorThresholds.UsageYellow);
            CpuUsageBarColor = CpuUsageColor;
        }
        else
        {
            CpuUsageText = "N/A";
            CpuUsagePercent = 0;
            CpuUsageColor = _mutedBrush;
            CpuUsageBarColor = Brushes.Transparent;
        }

        if (data.CpuFreqValid) // CPU 频率
            CpuFreqText = $"{data.CpuFreqMHz:F0} MHz";
        else
            CpuFreqText = "N/A";

        if (data.CpuTempValid)
        {
            CpuTempText = $"{data.CpuTemp:F0}°C";
            CpuTempPercent = _settings.CpuMaxTempC > 0 ? data.CpuTemp / _settings.CpuMaxTempC * 100 : 0;
            CpuTempColor = GetBrushForValue(data.CpuTemp, _settings.ColorThresholds.TempGreen, _settings.ColorThresholds.TempYellow);
            CpuTempBarColor = CpuTempColor;
        }
        else
        {
            CpuTempText = "N/A";
            CpuTempPercent = 0;
            CpuTempColor = _mutedBrush;
            CpuTempBarColor = Brushes.Transparent;
        }

        if (data.GpuUsageValid) // GPU
        {
            GpuUsageText = $"{data.GpuUsage:F1}%";
            GpuUsagePercent = data.GpuUsage;
            GpuUsageColor = GetBrushForValue(data.GpuUsage, _settings.ColorThresholds.UsageGreen, _settings.ColorThresholds.UsageYellow);
            GpuUsageBarColor = GpuUsageColor;
        }
        else
        {
            GpuUsageText = "N/A";
            GpuUsagePercent = 0;
            GpuUsageColor = _mutedBrush;
            GpuUsageBarColor = Brushes.Transparent;
        }

        if (data.GpuFreqValid) // GPU 频率
            GpuFreqText = $"{data.GpuFreqMHz:F0} MHz";
        else
            GpuFreqText = "N/A";

        if (data.GpuTempValid)
        {
            GpuTempText = $"{data.GpuTemp:F0}°C";
            GpuTempPercent = _settings.GpuMaxTempC > 0 ? data.GpuTemp / _settings.GpuMaxTempC * 100 : 0;
            GpuTempColor = GetBrushForValue(data.GpuTemp, _settings.ColorThresholds.TempGreen, _settings.ColorThresholds.TempYellow);
            GpuTempBarColor = GpuTempColor;
        }
        else
        {
            GpuTempText = "N/A";
            GpuTempPercent = 0;
            GpuTempColor = _mutedBrush;
            GpuTempBarColor = Brushes.Transparent;
        }

        if (data.MemoryValid && data.MemoryTotalGB > 0) // 内存
        {
            double memPercent = data.MemoryUsedGB / data.MemoryTotalGB * 100;
            MemoryText = $"{data.MemoryUsedGB:F1} GB ({memPercent:F1}%)";
            MemoryPercent = memPercent;
            MemoryColor = GetBrushForValue(MemoryPercent, _settings.ColorThresholds.UsageGreen, _settings.ColorThresholds.UsageYellow);
            MemoryBarColor = MemoryColor;
        }
        else if (data.MemoryValid)
        {
            // 只有百分比，没有总量
            MemoryText = $"{data.MemoryUsedGB:F1}%";
            MemoryPercent = data.MemoryUsedGB;
            MemoryColor = GetBrushForValue(MemoryPercent, _settings.ColorThresholds.UsageGreen, _settings.ColorThresholds.UsageYellow);
            MemoryBarColor = MemoryColor;
        }
        else
        {
            MemoryText = "N/A";
            MemoryPercent = 0;
            MemoryColor = _mutedBrush;
            MemoryBarColor = Brushes.Transparent;
        }

        if (data.BatteryValid) // 电池功耗
        {
            BatteryText = $"{data.BatteryWatt:F2} W";
            BatteryPercent = Math.Min(data.BatteryWatt / 100 * 100, 100);
            BatteryColor = GetBrushForValue(data.BatteryWatt, 30, 60);
            BatteryBarColor = BatteryColor;
        }
        else
        {
            BatteryText = "N/A";
            BatteryPercent = 0;
            BatteryColor = _mutedBrush;
            BatteryBarColor = Brushes.Transparent;
        }

        // 磁盘
        DiskReadText = data.DiskValid ? FormatBytesPerSec(data.DiskReadBps) : "N/A";
        DiskWriteText = data.DiskValid ? FormatBytesPerSec(data.DiskWriteBps) : "N/A";

        // 网络
        NetUpText = data.NetValid ? FormatBytesPerSec(data.NetUpBps) : "N/A";
        NetDownText = data.NetValid ? FormatBytesPerSec(data.NetDownBps) : "N/A";
    }

    /// <summary>
    /// 切换 LED 灯效模式
    /// </summary>
    public void SetLedMode(LedMode mode)
    {
        _currentLedMode = mode;
        _ledEffect = LedEffectFactory.Create(mode);
        _ledStartTime = _ledPausedAt ?? DateTime.Now;
        ResetLedIdleTimer();
    }

    /// <summary>
    /// 重置 LED 空闲恢复定时器
    /// </summary>
    private void ResetLedIdleTimer()
    {
        if (_ledIdleTimer == null)
            return;

        _ledIdleTimer.Stop();
        if (_ledPausedAt.HasValue)
        {
            _resumeIdleTimer = true;
            return;
        }

        if (_settings.LedIdleRestoreSeconds <= 0)
            return;

        TimeSpan remaining = TimeSpan.FromSeconds(_settings.LedIdleRestoreSeconds) - (DateTime.Now - _ledStartTime);
        _ledIdleTimer.Interval = remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        _ledIdleTimer.Start();
    }

    internal void PauseLed()
    {
        _ledPausedAt = DateTime.Now;
        _resumeIdleTimer = _ledIdleTimer?.IsEnabled == true;
        _ledIdleTimer?.Stop();
    }

    internal void ResumeLed()
    {
        if (_ledPausedAt is not DateTime pausedAt)
            return;

        _ledStartTime += DateTime.Now - pausedAt;
        _ledPausedAt = null;
        if (_resumeIdleTimer)
            ResetLedIdleTimer();
    }

    /// <summary>
    /// LED 空闲超时，恢复为默认灯效
    /// </summary>
    private void OnLedIdleTimeout(object? sender, EventArgs e)
    {
        _ledIdleTimer?.Stop();

        LedMode defaultMode = (LedMode)_settings.DefaultLedMode;
        if (_settings.DefaultLedMode >= 0 && _settings.DefaultLedMode <= 19)
        {
            _currentLedMode = defaultMode;
            _ledEffect = LedEffectFactory.Create(defaultMode);
            _ledStartTime = DateTime.Now;
        }
    }

    /// <summary>
    /// 更新 LED 灯效帧（每帧调用，由 CompositionTarget.Rendering 驱动）
    /// </summary>
    public void UpdateLed()
    {
        long elapsedMs = (long)(DateTime.Now - _ledStartTime).TotalMilliseconds;
        LedColor color = _ledEffect.Update(elapsedMs);
        LedGreen = color.Green;
        LedRed = color.Red;
        LedYellow = color.Yellow;
    }

    /// <summary>
    /// 处理命名管道 hook 消息：设置灯效
    /// </summary>
    public void HandleHookMessage(HookMessage msg)
    {
        if (msg.LedMode >= 0 && msg.LedMode <= 19)
            SetLedMode((LedMode)msg.LedMode);
        else
            SetLedMode(LedMode.Taichi);
    }

    private static string FormatBytesPerSec(double bps)
    {
        if (bps < 1024)
            return $"{bps:F0} B/s";
        if (bps < 1024 * 1024)
            return $"{bps / 1024:F1} KB/s";

        return $"{bps / (1024 * 1024):F1} MB/s";
    }

    private Brush GetBrushForValue(double value, double greenThreshold, double yellowThreshold)
    {
        if (value < greenThreshold)
            return _healthyBrush;
        if (value < yellowThreshold)
            return _warningBrush;

        return _criticalBrush;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        SolidColorBrush brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void SetProperty<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, PropertyChangedArgs.GetOrAdd(
            name, static propertyName => new PropertyChangedEventArgs(propertyName)));
    }

    /// <summary>
    /// 绿灯当前颜色
    /// </summary>
    public Color LedGreen
    {
        get => _ledGreen;
        set => SetProperty(ref _ledGreen, value, nameof(LedGreen));
    }

    /// <summary>
    /// 红灯当前颜色
    /// </summary>
    public Color LedRed
    {
        get => _ledRed;
        set => SetProperty(ref _ledRed, value, nameof(LedRed));
    }

    /// <summary>
    /// 黄灯当前颜色
    /// </summary>
    public Color LedYellow
    {
        get => _ledYellow;
        set => SetProperty(ref _ledYellow, value, nameof(LedYellow));
    }

    /// <summary>
    /// CPU 使用率文本
    /// </summary>
    public string CpuUsageText
    {
        get => _cpuUsageText;
        set => SetProperty(ref _cpuUsageText, value, nameof(CpuUsageText));
    }

    /// <summary>
    /// CPU 频率文本
    /// </summary>
    public string CpuFreqText
    {
        get => _cpuFreqText;
        set => SetProperty(ref _cpuFreqText, value, nameof(CpuFreqText));
    }

    /// <summary>
    /// CPU 温度文本
    /// </summary>
    public string CpuTempText
    {
        get => _cpuTempText;
        set => SetProperty(ref _cpuTempText, value, nameof(CpuTempText));
    }

    /// <summary>
    /// CPU 使用率百分比（0-100）
    /// </summary>
    public double CpuUsagePercent
    {
        get => _cpuUsagePercent;
        set => SetProperty(ref _cpuUsagePercent, value, nameof(CpuUsagePercent));
    }

    /// <summary>
    /// CPU 温度百分比（进度条用）
    /// </summary>
    public double CpuTempPercent
    {
        get => _cpuTempPercent;
        set => SetProperty(ref _cpuTempPercent, value, nameof(CpuTempPercent));
    }

    /// <summary>
    /// CPU 使用率文本颜色
    /// </summary>
    public Brush CpuUsageColor
    {
        get => _cpuUsageColor;
        set => SetProperty(ref _cpuUsageColor, value, nameof(CpuUsageColor));
    }

    /// <summary>
    /// CPU 温度文本颜色
    /// </summary>
    public Brush CpuTempColor
    {
        get => _cpuTempColor;
        set => SetProperty(ref _cpuTempColor, value, nameof(CpuTempColor));
    }

    /// <summary>
    /// CPU 使用率进度条颜色
    /// </summary>
    public Brush CpuUsageBarColor
    {
        get => _cpuUsageBarColor;
        set => SetProperty(ref _cpuUsageBarColor, value, nameof(CpuUsageBarColor));
    }

    /// <summary>
    /// CPU 温度进度条颜色
    /// </summary>
    public Brush CpuTempBarColor
    {
        get => _cpuTempBarColor;
        set => SetProperty(ref _cpuTempBarColor, value, nameof(CpuTempBarColor));
    }

    /// <summary>
    /// GPU 使用率文本
    /// </summary>
    public string GpuUsageText
    {
        get => _gpuUsageText;
        set => SetProperty(ref _gpuUsageText, value, nameof(GpuUsageText));
    }

    /// <summary>
    /// GPU 频率文本
    /// </summary>
    public string GpuFreqText
    {
        get => _gpuFreqText;
        set => SetProperty(ref _gpuFreqText, value, nameof(GpuFreqText));
    }

    /// <summary>
    /// GPU 温度文本
    /// </summary>
    public string GpuTempText
    {
        get => _gpuTempText;
        set => SetProperty(ref _gpuTempText, value, nameof(GpuTempText));
    }

    /// <summary>
    /// GPU 使用率百分比（0-100）
    /// </summary>
    public double GpuUsagePercent
    {
        get => _gpuUsagePercent;
        set => SetProperty(ref _gpuUsagePercent, value, nameof(GpuUsagePercent));
    }

    /// <summary>
    /// GPU 温度百分比（进度条用）
    /// </summary>
    public double GpuTempPercent
    {
        get => _gpuTempPercent;
        set => SetProperty(ref _gpuTempPercent, value, nameof(GpuTempPercent));
    }

    /// <summary>
    /// GPU 使用率文本颜色
    /// </summary>
    public Brush GpuUsageColor
    {
        get => _gpuUsageColor;
        set => SetProperty(ref _gpuUsageColor, value, nameof(GpuUsageColor));
    }

    /// <summary>
    /// GPU 温度文本颜色
    /// </summary>
    public Brush GpuTempColor
    {
        get => _gpuTempColor;
        set => SetProperty(ref _gpuTempColor, value, nameof(GpuTempColor));
    }

    /// <summary>
    /// GPU 使用率进度条颜色
    /// </summary>
    public Brush GpuUsageBarColor
    {
        get => _gpuUsageBarColor;
        set => SetProperty(ref _gpuUsageBarColor, value, nameof(GpuUsageBarColor));
    }

    /// <summary>
    /// GPU 温度进度条颜色
    /// </summary>
    public Brush GpuTempBarColor
    {
        get => _gpuTempBarColor;
        set => SetProperty(ref _gpuTempBarColor, value, nameof(GpuTempBarColor));
    }

    /// <summary>
    /// 内存使用文本
    /// </summary>
    public string MemoryText
    {
        get => _memoryText;
        set => SetProperty(ref _memoryText, value, nameof(MemoryText));
    }

    /// <summary>
    /// 电池功耗文本
    /// </summary>
    public string BatteryText
    {
        get => _batteryText;
        set => SetProperty(ref _batteryText, value, nameof(BatteryText));
    }

    /// <summary>
    /// 内存使用百分比
    /// </summary>
    public double MemoryPercent
    {
        get => _memoryPercent;
        set => SetProperty(ref _memoryPercent, value, nameof(MemoryPercent));
    }

    /// <summary>
    /// 电池百分比
    /// </summary>
    public double BatteryPercent
    {
        get => _batteryPercent;
        set => SetProperty(ref _batteryPercent, value, nameof(BatteryPercent));
    }

    /// <summary>
    /// 内存文本颜色
    /// </summary>
    public Brush MemoryColor
    {
        get => _memoryColor;
        set => SetProperty(ref _memoryColor, value, nameof(MemoryColor));
    }

    /// <summary>
    /// 电池文本颜色
    /// </summary>
    public Brush BatteryColor
    {
        get => _batteryColor;
        set => SetProperty(ref _batteryColor, value, nameof(BatteryColor));
    }

    /// <summary>
    /// 内存进度条颜色
    /// </summary>
    public Brush MemoryBarColor
    {
        get => _memoryBarColor;
        set => SetProperty(ref _memoryBarColor, value, nameof(MemoryBarColor));
    }

    /// <summary>
    /// 电池进度条颜色
    /// </summary>
    public Brush BatteryBarColor
    {
        get => _batteryBarColor;
        set => SetProperty(ref _batteryBarColor, value, nameof(BatteryBarColor));
    }

    /// <summary>
    /// 磁盘读取速度文本
    /// </summary>
    public string DiskReadText
    {
        get => _diskReadText;
        set => SetProperty(ref _diskReadText, value, nameof(DiskReadText));
    }

    /// <summary>
    /// 磁盘写入速度文本
    /// </summary>
    public string DiskWriteText
    {
        get => _diskWriteText;
        set => SetProperty(ref _diskWriteText, value, nameof(DiskWriteText));
    }

    /// <summary>
    /// 网络上传速度文本
    /// </summary>
    public string NetUpText
    {
        get => _netUpText;
        set => SetProperty(ref _netUpText, value, nameof(NetUpText));
    }

    /// <summary>
    /// 网络下载速度文本
    /// </summary>
    public string NetDownText
    {
        get => _netDownText;
        set => SetProperty(ref _netDownText, value, nameof(NetDownText));
    }

    /// <summary>
    /// 采集状态文本
    /// </summary>
    public string MonitorStatusText
    {
        get => _monitorStatusText;
        set => SetProperty(ref _monitorStatusText, value, nameof(MonitorStatusText));
    }

    /// <summary>
    /// 采集状态颜色
    /// </summary>
    public Brush MonitorStatusColor
    {
        get => _monitorStatusColor;
        set => SetProperty(ref _monitorStatusColor, value, nameof(MonitorStatusColor));
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        ThemeService.ThemeChanged -= OnThemeChanged;
        _ledIdleTimer?.Stop();
        _ledIdleTimer = null;
    }
}