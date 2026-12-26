using MagicCenterHub.Models;
using MagicCenterHub.Services;
using MagicCenterHub.ViewModels;
using System.ComponentModel;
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
    private readonly WindowPlacement _placement;
    private readonly MainViewModel _viewModel;
    private readonly HardwareMonitorService _hwMonitor;
    private readonly NamedPipeListenerService _pipeListener;
    private Settings _settings;
    private readonly HudTaskbarService _hudTaskbar;
    private readonly Size _hudSize;
    private bool? _standby;
    private bool _followHudPosition;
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
        _placement = new WindowPlacement(this);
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
            Dispatcher.InvokeAsync(() =>
            {
                if (!_settings.HideLed)
                    _viewModel.HandleHookMessage(msg);
            });

        IsVisibleChanged += (_, _) => _viewModel.SetLedVisible(IsVisible && !_settings.HideLed);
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
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _placement.RestoreNormalWindowState();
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
        _placement.RestoreNormalWindowState();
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
        if (!_placement.TrySetBestScreenPosition())
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    private bool SetHudPosition(WinForms.Screen hudScreen)
    {
        _followHudPosition = true;
        _placement.RestoreNormalWindowState();
        Matrix transform = _placement.GetWindowTransform();
        Drawing.Rectangle bounds = WindowPlacement.CalculateHudBounds(hudScreen.Bounds, _hudSize, transform);
        if (_isFullScreen)
        {
            _normalLeft = bounds.Left / transform.M11;
            _normalTop = bounds.Top / transform.M22;

            return ApplyFullScreenBounds(hudScreen);
        }

        Width = bounds.Width / transform.M11;
        Height = bounds.Height / transform.M22;

        return _placement.MoveToScreenBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }

    /// <summary>
    /// 按启动时的自动定位规则，将窗口移动到 HUD 或最接近窗口尺寸的小屏幕。
    /// </summary>
    public void MoveToAutoPosition()
    {
        _placement.RestoreNormalWindowState();
        WinForms.Screen? hudScreen = DisplayLocator.FindHudScreen();
        bool positioned = hudScreen != null
            ? SetHudPosition(hudScreen)
            : !_settings.AutoStandbyOnHudDisconnect && _placement.TrySetBestScreenPosition();
        if (positioned)
            SaveWindowPosition();
    }

    private void SaveWindowPosition()
    {
        if (IsInStandby || _placement.IsMinimized ||
            (_settings.AutoStandbyOnHudDisconnect && DisplayLocator.FindHudScreen() == null))
            return;

        _placement.RestoreNormalWindowState();
        if (Left == _settings.WindowLeft && Top == _settings.WindowTop)
            return;

        if (SettingsService.Save(_settings with { WindowLeft = Left, WindowTop = Top }))
        {
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
        }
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
        Matrix transform = _placement.GetWindowTransform();
        Width = area.Width / transform.M11;
        Height = area.Height / transform.M22;

        return _placement.MoveToScreenBounds(area.Left, area.Top, area.Width, area.Height);
    }

    /// <summary>
    /// 应用新配置（窗口置顶、采集间隔、LED 显隐与面板布局等）
    /// </summary>
    public void ApplySettings(Settings newSettings)
    {
        _settings = newSettings;
        Topmost = newSettings.WindowTopMost;
        _hwMonitor.UpdateInterval(newSettings.PollIntervalMs);
        _viewModel.ApplySettings(newSettings);
        ApplyLedVisibility();
        ApplyPanelOrder();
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

        _viewModel.SetLedVisible(IsVisible && !hideLed);
        if (hideLed)
        {
            _viewModel.PauseLed();
            _pipeListener.Stop();
        }
        else
        {
            _pipeListener.Start();
            if (!IsInStandby)
                _viewModel.ResumeLed();
        }
    }

    private void ApplyPanelOrder()
    {
        List<string> order = SettingsValidator.NormalizePanelOrder(_settings.PanelOrder);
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
        _placement.RestoreNormalWindowState();
        System.Drawing.Rectangle area = primary.WorkingArea;
        double scale = _placement.GetWindowTransform().M11;
        Left = area.Left / scale + (area.Width / scale - Width) / 2;
        Top = area.Top / scale + (area.Height / scale - Height) / 2;
    }

    /// <summary>
    /// 移动窗口到指定预设位置
    /// </summary>
    public void MoveToPosition(double left, double top)
    {
        _followHudPosition = false;
        _placement.RestoreNormalWindowState();
        Left = left;
        Top = top;
        SaveWindowPosition();
    }
}
