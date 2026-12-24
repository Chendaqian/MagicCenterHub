using MagicCenterHub.Models;
using MagicCenterHub.Services;
using MagicCenterHub.ViewModels;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub;

/// <summary>
/// 主窗口：硬件监控悬浮窗 + LED 灯效指示
/// </summary>
public partial class MainWindow : Window
{
    private const int HudHorizontalOverhangDip = 1;
    private const int SwShowNoActivate = 4;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private static readonly string[] DefaultPanelOrder = ["Cpu", "Gpu", "RamPower", "DiskNetwork"];
    private readonly MainViewModel _viewModel;
    private readonly HardwareMonitorService _hwMonitor;
    private readonly NamedPipeListenerService _pipeListener;
    private readonly Settings _settings;
    private readonly HudTaskbarService _hudTaskbar;
    private readonly Size _hudSize;
    private bool? _standby;
    private bool _followHudPosition;
    private bool _isLedRunning;
    private bool _isFullScreen;
    private double _normalLeft;
    private double _normalTop;
    private double _normalWidth;
    private double _normalHeight;

    /// <summary>
    /// 数据绑定 ViewModel
    /// </summary>
    public MainViewModel ViewModel => _viewModel;

    /// <summary>
    /// 当前配置
    /// </summary>
    public Settings Settings => _settings;

    internal bool IsInStandby => _standby == true;

    /// <summary>
    /// 初始化主窗口
    /// </summary>
    internal MainWindow(Settings settings, HudTaskbarService hudTaskbar)
    {
        InitializeComponent();
        _hudSize = new Size(Width, Height);
        _settings = settings;
        _hudTaskbar = hudTaskbar;
        _viewModel = new MainViewModel(settings);
        DataContext = _viewModel;

        Topmost = settings.WindowTopMost;
        _hwMonitor = new HardwareMonitorService();
        _hwMonitor.DataUpdated += _viewModel.UpdateHardwareData;
        _pipeListener = new NamedPipeListenerService();
        _pipeListener.HookMessageReceived += msg =>
            Dispatcher.InvokeAsync(() => _viewModel.HandleHookMessage(msg));

        ApplyPanelOrder();
        ApplyLedVisibility();
    }

    internal void UpdateHudState(WinForms.Screen? screen, bool layoutChanged)
    {
        bool standby = _settings.AutoStandbyOnHudDisconnect && screen == null;
        if (_standby == standby)
        {
            if (_settings.AutoStandbyOnHudDisconnect && screen != null && (layoutChanged || _followHudPosition))
                SetHudPosition(screen);

            return;
        }

        bool resuming = IsInStandby;
        _standby = standby;
        if (standby)
        {
            Hide();
            StopLedAnimation();
            _viewModel.PauseLed();
            _hwMonitor.Stop();
            return;
        }

        if (screen != null)
        {
            if (resuming)
                Show(); // 隐藏期间修改 WPF 的 WindowState 不一定能还原原生窗口。

            SetHudPosition(screen);
        }
        else if (resuming)
        {
            if (_isFullScreen)
                ToggleFullScreen();

            CenterOnPrimaryScreen();
        }
        else
            RestoreWindowPosition();

        if (!_settings.HideLed)
            _viewModel.ResumeLed();
        if (!IsVisible)
            Show();
        _hwMonitor.Start(_settings.PollIntervalMs);
        if (!_settings.HideLed)
            StartLedAnimation();
    }

    private void StartLedAnimation()
    {
        if (_isLedRunning) return;
        _isLedRunning = true;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopLedAnimation()
    {
        if (!_isLedRunning) return;
        _isLedRunning = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (IsVisible)
            _viewModel.UpdateLed();
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        RestoreNormalWindowState();
        Focus();
        bool wasFollowing = _followHudPosition;
        Point start = new(Left, Top);
        _followHudPosition = false;
        DragMove();
        if (start.X == Left && start.Y == Top)
            _followHudPosition = wasFollowing;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        RestoreNormalWindowState();
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
        double left = Left;
        double top = Top;

        switch (e.Key)
        {
            case Key.Left:
                left -= step;
                break;

            case Key.Right:
                left += step;
                break;

            case Key.Up:
                top -= step;
                break;

            case Key.Down:
                top += step;
                break;

            default:
                return;
        }

        MoveToPosition(left, top);
        e.Handled = true;
    }

    private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Application.Current is App app)
            app.ShowTrayMenu();

        e.Handled = true;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        SaveWindowPosition();
        e.Cancel = true;
        Hide();
    }

    /// <summary>
    /// 退出应用程序，释放资源并关闭进程
    /// </summary>
    public void ExitApp()
    {
        SaveWindowPosition();
        Hide();
        StopLedAnimation();
        _viewModel.Dispose();
        _hwMonitor.Dispose();
        _pipeListener.Dispose();
        Application.Current.Shutdown();
    }

    private void RestoreWindowPosition()
    {
        // HUD 未连接或无法识别时，回退到用户保存的位置。
        if (!double.IsNaN(_settings.WindowLeft) && !double.IsNaN(_settings.WindowTop) &&
            _settings.WindowLeft != -1 && _settings.WindowTop != -1)
        {
            Left = _settings.WindowLeft;
            Top = _settings.WindowTop;
            return;
        }

        // 首次启动：找最接近窗口尺寸的小屏幕
        if (!TrySetBestScreenPosition())
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    private Matrix GetWindowTransform()
    {
        // 从托盘首次恢复时窗口尚未显示，先创建句柄以获取实际 DPI。
        nint handle = new WindowInteropHelper(this).EnsureHandle();

        return HwndSource.FromHwnd(handle)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
    }

    private bool SetHudPosition(WinForms.Screen hudScreen)
    {
        _followHudPosition = true;
        RestoreNormalWindowState();
        Drawing.Rectangle bounds = hudScreen.Bounds;
        Matrix transform = GetWindowTransform();
        int horizontalOverhang = (int)Math.Round(HudHorizontalOverhangDip * transform.M11);
        int x = bounds.Left - horizontalOverhang;
        if (_isFullScreen)
        {
            _normalLeft = x / transform.M11;
            _normalTop = bounds.Top / transform.M22;

            return ApplyFullScreenBounds(hudScreen);
        }

        int width = Math.Min((int)Math.Round(_hudSize.Width * transform.M11), bounds.Width + horizontalOverhang * 2);
        int height = Math.Min((int)Math.Round(_hudSize.Height * transform.M22), bounds.Height);
        Width = width / transform.M11;
        Height = height / transform.M22;

        return MoveToScreenBounds(x, bounds.Top, width, height);
    }

    private bool MoveToScreenPoint(int x, int y)
    {
        Matrix transform = GetWindowTransform();
        int width = (int)Math.Round(Width * transform.M11);
        int height = (int)Math.Round(Height * transform.M22);

        return MoveToScreenBounds(x, y, width, height);
    }

    private bool MoveToScreenBounds(int x, int y, int width, int height)
    {
        nint handle = new WindowInteropHelper(this).EnsureHandle();
        if (IsIconic(handle) || IsZoomed(handle))
            return false;

        if (GetWindowRect(handle, out NativeRect rect) && rect.Left == x && rect.Top == y &&
            rect.Right - rect.Left == width && rect.Bottom - rect.Top == height)
            return true;

        return SetWindowPos(handle, 0, x, y, width, height, SwpNoZOrder | SwpNoActivate);
    }

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint handle);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint handle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint handle, int command);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint handle, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint handle, nint insertAfter, int x, int y, int width, int height, uint flags);

    private bool TrySetBestScreenPosition()
    {
        WinForms.Screen? bestScreen = FindBestScreen();
        if (bestScreen == null)
            return false;

        System.Drawing.Rectangle area = bestScreen.WorkingArea;

        return MoveToScreenPoint(area.Left, area.Top);
    }

    private System.Windows.Forms.Screen? FindBestScreen()
    {
        System.Windows.Forms.Screen? bestScreen = null;
        double bestDiff = double.MaxValue;
        Matrix transform = GetWindowTransform();

        foreach (WinForms.Screen screen in DisplayLocator.GetScreens())
        {
            double diff = Math.Abs(screen.Bounds.Width - Width * transform.M11) +
                Math.Abs(screen.Bounds.Height - Height * transform.M22);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestScreen = screen;
            }
        }
        return bestScreen;
    }

    /// <summary>
    /// 按启动时的自动定位规则，将窗口移动到 HUD 或最接近窗口尺寸的小屏幕。
    /// </summary>
    public void MoveToAutoPosition()
    {
        RestoreNormalWindowState();
        WinForms.Screen? hudScreen = DisplayLocator.FindHudScreen();
        bool positioned = hudScreen != null
            ? SetHudPosition(hudScreen)
            : !_settings.AutoStandbyOnHudDisconnect && TrySetBestScreenPosition();
        if (positioned)
            SaveWindowPosition();
    }

    private void SaveWindowPosition()
    {
        if (IsInStandby || IsIconic(new WindowInteropHelper(this).Handle) ||
            (_settings.AutoStandbyOnHudDisconnect && DisplayLocator.FindHudScreen() == null))
            return;

        RestoreNormalWindowState();
        _settings.WindowLeft = Left;
        _settings.WindowTop = Top;
        SettingsService.Save(_settings);
    }

    private void RestoreNormalWindowState()
    {
        // 热插拔后 WPF 可能报告 Normal，但 Windows 仍在显示最小化图标。
        nint handle = new WindowInteropHelper(this).Handle;
        if (IsVisible && (IsIconic(handle) || IsZoomed(handle)))
            ShowWindow(handle, SwShowNoActivate);

        if (WindowState != WindowState.Normal)
            WindowState = WindowState.Normal;
    }

    /// <summary>
    /// 切换全屏显示（在当前屏幕最大化）
    /// </summary>
    public void ToggleFullScreen()
    {
        if (_isFullScreen)
        {
            // 退出全屏：恢复之前的位置和大小
            Left = _normalLeft;
            Top = _normalTop;
            Width = _normalWidth;
            Height = _normalHeight;
            _isFullScreen = false;
        }
        else
        {
            // 进入全屏：保存当前状态
            _normalLeft = Left;
            _normalTop = Top;
            _normalWidth = Width;
            _normalHeight = Height;

            ApplyFullScreenBounds(WinForms.Screen.FromHandle(new WindowInteropHelper(this).Handle));
            _isFullScreen = true;
        }
    }

    private bool ApplyFullScreenBounds(WinForms.Screen screen)
    {
        Drawing.Rectangle area = _hudTaskbar.HasHiddenTaskbar(screen)
            ? screen.Bounds
            : screen.WorkingArea;
        Matrix transform = GetWindowTransform();
        Width = area.Width / transform.M11;
        Height = area.Height / transform.M22;

        return MoveToScreenBounds(area.Left, area.Top, area.Width, area.Height);
    }

    /// <summary>
    /// 应用新配置（窗口置顶、采集间隔、LED 显隐与面板布局等）
    /// </summary>
    public void ApplySettings(Settings newSettings)
    {
        Topmost = newSettings.WindowTopMost;
        _hwMonitor.UpdateInterval(newSettings.PollIntervalMs);
        ApplyLedVisibility();
        ApplyPanelOrder();
    }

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

    private void ApplyLedVisibility()
    {
        bool hideLed = _settings.HideLed;
        LedColumn.Width = hideLed
            ? new GridLength(0)
            : new GridLength(112);
        LedPanel.Visibility = hideLed
            ? Visibility.Collapsed
            : Visibility.Visible;
        PanelsGrid.Margin = hideLed
            ? new Thickness(8)
            : new Thickness(0, 8, 8, 8);

        if (hideLed)
        {
            StopLedAnimation();
            _viewModel.PauseLed();
            _pipeListener.Stop();
        }
        else
        {
            _pipeListener.Start();
            if (!IsInStandby)
            {
                _viewModel.ResumeLed();
                StartLedAnimation();
            }
        }
    }

    private void ApplyPanelOrder()
    {
        List<string> order = NormalizePanelOrder(_settings.PanelOrder);
        _settings.PanelOrder = order;

        ColumnDefinition[] columns = [PanelCol0, PanelCol1, PanelCol2, PanelCol3];
        for (int index = 0; index < order.Count; index++)
        {
            (UIElement panel, double weight) = order[index] switch
            {
                "Cpu" => ((UIElement)CpuPanel, 1.0),
                "Gpu" => (GpuPanel, 1.0),
                "RamPower" => (RamPowerPanel, 1.1),
                _ => (DiskNetworkPanel, 1.2)
            };

            columns[index].Width = new GridLength(weight, GridUnitType.Star);
            Grid.SetColumn(panel, index * 2);
        }
    }

    /// <summary>
    /// 移动窗口到主屏幕（笔记本屏幕）中心
    /// </summary>
    public void MoveToPrimaryScreenCenter()
    {
        CenterOnPrimaryScreen();
        SaveWindowPosition();
    }

    private void CenterOnPrimaryScreen()
    {
        WinForms.Screen? primary = WinForms.Screen.PrimaryScreen;
        if (primary == null)
            return;

        _followHudPosition = false;
        RestoreNormalWindowState();
        System.Drawing.Rectangle area = primary.WorkingArea;
        double scale = GetWindowTransform().M11;
        Left = area.Left / scale + (area.Width / scale - Width) / 2;
        Top = area.Top / scale + (area.Height / scale - Height) / 2;
    }

    /// <summary>
    /// 移动窗口到指定预设位置
    /// </summary>
    public void MoveToPosition(double left, double top)
    {
        _followHudPosition = false;
        RestoreNormalWindowState();
        Left = left;
        Top = top;
        SaveWindowPosition();
    }
}