using MagicCenterHub.Models;
using MagicCenterHub.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Shapes = System.Windows.Shapes;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub;

/// <summary>
/// 应用程序入口：单实例、托盘图标、开机自启
/// </summary>
public partial class App : Application
{
    private const string AppName = "MagicCenterHub";
    private const string RegRunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const string ToggleWindowIconGeometry = "M12,9A3,3 0 0,0 9,12A3,3 0 0,0 12,15A3,3 0 0,0 15,12A3,3 0 0,0 12,9M12,17A5,5 0 0,1 7,12A5,5 0 0,1 12,7A5,5 0 0,1 17,12A5,5 0 0,1 12,17M12,4.5C7,4.5 2.73,7.61 1,12C2.73,16.39 7,19.5 12,19.5C17,19.5 21.27,16.39 23,12C21.27,7.61 17,4.5 12,4.5Z";
    private const string PositionIconGeometry = "M12,2C8.13,2 5,5.13 5,9C5,14.25 12,22 12,22C12,22 19,14.25 19,9C19,5.13 15.87,2 12,2M12,4A5,5 0 0,1 17,9C17,11.88 14.12,16.19 12,18.88C9.92,16.21 7,11.85 7,9A5,5 0 0,1 12,4M12,6.5A2.5,2.5 0 0,0 9.5,9A2.5,2.5 0 0,0 12,11.5A2.5,2.5 0 0,0 14.5,9A2.5,2.5 0 0,0 12,6.5Z";
    private const string AutoPositionIconGeometry = "M12,8A4,4 0 0,1 16,12A4,4 0 0,1 12,16A4,4 0 0,1 8,12A4,4 0 0,1 12,8M3.05,13H1V11H3.05C3.5,6.83 6.83,3.5 11,3.05V1H13V3.05C17.17,3.5 20.5,6.83 20.95,11H23V13H20.95C20.5,17.17 17.17,20.5 13,20.95V23H11V20.95C6.83,20.5 3.5,17.17 3.05,13M12,5A7,7 0 0,0 5,12A7,7 0 0,0 12,19A7,7 0 0,0 19,12A7,7 0 0,0 12,5Z";
    private const string DefaultScreenIconGeometry = "M21,16H3V4H21M21,2H3C1.89,2 1,2.89 1,4V16A2,2 0 0,0 3,18H10V20H8V22H16V20H14V18H21A2,2 0 0,0 23,16V4C23,2.89 22.1,2 21,2Z";
    private const string FullScreenIconGeometry = "M5,5H10V7H7V10H5V5M14,5H19V10H17V7H14V5M17,14H19V19H14V17H17V14M10,17V19H5V14H7V17H10Z";
    private const string PresetPinIconGeometry = "M16,12V4H17V2H7V4H8V12L6,14V16H11.2V22H12.8V16H18V14L16,12M8.8,14L10,12.8V4H14V12.8L15.2,14H8.8Z";
    private const string SettingsIconGeometry = "M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.33 19.5,12C19.5,11.67 19.47,11.34 19.43,11L21.54,9.37C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.96 19.05,5.05L16.56,6.05C16.04,5.66 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.66 7.44,6.05L4.95,5.05C4.73,4.96 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.37L4.57,11C4.53,11.34 4.5,11.67 4.5,12C4.5,12.33 4.53,12.65 4.57,13L2.46,14.63C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.04 4.95,18.95L7.44,17.95C7.96,18.34 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.68 16.04,18.34 16.56,17.95L19.05,18.95C19.27,19.04 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.63L19.43,12.97Z";
    private const string RestartIconGeometry = "M17.65,6.35C16.2,4.9 14.21,4 12,4C7.58,4 4,7.58 4,12C4,16.42 7.58,20 12,20C15.73,20 18.84,17.45 19.73,14H17.65C16.83,16.33 14.61,18 12,18C8.69,18 6,15.31 6,12C6,8.69 8.69,6 12,6C13.66,6 15.14,6.69 16.22,7.78L13,11H20V4L17.65,6.35Z";
    private const string ExitIconGeometry = "M13,3H11V11H13V3M17.83,5.17L16.41,6.59C18.05,8.23 19,10.5 19,13A7,7 0 0,1 12,20A7,7 0 0,1 5,13C5,10.5 5.95,8.23 7.59,6.59L6.17,5.17C4.15,7.19 3,10 3,13A9,9 0 0,0 12,22A9,9 0 0,0 21,13C21,10 19.85,7.19 17.83,5.17Z";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private readonly HudTaskbarService _hudTaskbar = new();
    private readonly HudCursorGuard _hudCursor = new();
    private HudDisplayMonitor? _hudMonitor;
    private bool _restartRequested;
    private MainWindow? _mainWindow;
    private WinForms.NotifyIcon? _trayIcon;
    private ContextMenu? _trayMenu;
    private Window? _trayMenuHostWindow;
    private int _trayMenuRequestVersion;

    protected override void OnStartup(StartupEventArgs e)
    {
        // 命令行参数处理
        if (e.Args.Length > 0)
        {
            string arg = e.Args[0].ToLowerInvariant();
            if (arg == "/register")
            {
                RegisterStartup();
                Shutdown();
                return;
            }
            if (arg == "/unregister")
            {
                UnregisterStartup();
                Shutdown();
                return;
            }
        }

        // 单实例检测
        _mutex = new Mutex(true, AppName, out _ownsMutex);
        if (!_ownsMutex)
        {
            // 激活已有实例
            Process current = Process.GetCurrentProcess();
            foreach (Process proc in Process.GetProcessesByName(current.ProcessName))
            {
                if (proc.Id != current.Id)
                {
                    NativeMethods.SetForegroundWindow(proc.MainWindowHandle);
                    break;
                }
            }
            Shutdown();
            return;
        }

        base.OnStartup(e);

        // 悬浮窗仅绘制文字和简单图形，使用软件渲染降低常驻内存占用。
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        JumpList.SetJumpList(this, new JumpList
        {
            ShowRecentCategory = false,
            ShowFrequentCategory = false
        });

        Settings settings = SettingsService.Load();
        ThemeService.Apply(settings.Theme);
        ThemeService.StartSystemThemeTracking();
        _mainWindow = new MainWindow(settings, _hudTaskbar);
        SetupTrayIcon();
        _hudMonitor = new HudDisplayMonitor(ApplyHudState);
        UpdateHudMonitoring(settings);

        // 启动后回收一次，减少初始内存占用
        GC.Collect(2, GCCollectionMode.Forced, false);
    }

    private void UpdateHudMonitoring(Settings settings)
    {
        _hudMonitor?.SetEnabled(settings.HideHudTaskbar || settings.BlockHudCursor || settings.AutoStandbyOnHudDisconnect);
    }

    private void ApplyHudState(WinForms.Screen? screen, bool layoutChanged)
    {
        if (_mainWindow == null)
            return;

        Settings settings = _mainWindow.Settings;
        _hudTaskbar.Refresh(settings.HideHudTaskbar ? screen : null, settings.RestoreHudTaskbarOnExit);
        _hudCursor.Refresh(settings.BlockHudCursor ? screen : null);
        _mainWindow.UpdateHudState(screen, layoutChanged);
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new WinForms.NotifyIcon
        {
            Text = AppName,
            Visible = true,
            Icon = CreateTrayIcon()
        };

        RefreshTrayMenu();

        _trayIcon.DoubleClick += (_, _) => ToggleWindow();
        _trayIcon.MouseUp += (_, args) =>
        {
            if (args.Button == WinForms.MouseButtons.Right)
                ShowTrayMenu();
        };
    }

    /// <summary>
    /// 刷新托盘右键菜单（预设变化时调用）
    /// </summary>
    private void RefreshTrayMenu()
    {
        Style menuStyle = (Style)FindResource("TrayContextMenuStyle");
        Style itemStyle = (Style)FindResource("TrayMenuItemStyle");
        Style separatorStyle = (Style)FindResource("TrayMenuSeparatorStyle");

        ContextMenu menu = new()
        {
            Style = menuStyle
        };

        MenuItem toggleItem = CreateMenuItem("显隐主窗口", ToggleWindowIconGeometry, itemStyle, (_, _) => ToggleWindow(), out TextBlock toggleLabel);
        menu.Items.Add(toggleItem);

        MenuItem posMenu = CreateMenuItem("窗口位置", PositionIconGeometry, itemStyle);
        posMenu.Items.Add(CreateMenuItem("自动定位", AutoPositionIconGeometry, itemStyle, (_, _) => _mainWindow?.MoveToAutoPosition()));
        posMenu.Items.Add(CreateMenuItem("Default", DefaultScreenIconGeometry, itemStyle, (_, _) => _mainWindow?.MoveToPrimaryScreenCenter()));
        posMenu.Items.Add(CreateMenuItem("全屏", FullScreenIconGeometry, itemStyle, (_, _) => _mainWindow?.ToggleFullScreen()));

        if (_mainWindow?.Settings.PositionPresets.Count > 0)
        {
            posMenu.Items.Add(new Separator { Style = separatorStyle });
            foreach (WindowPositionPreset preset in _mainWindow.Settings.PositionPresets)
            {
                double left = preset.Left;
                double top = preset.Top;
                posMenu.Items.Add(CreateMenuItem(preset.Name, PresetPinIconGeometry, itemStyle, (_, _) => _mainWindow?.MoveToPosition(left, top)));
            }
        }

        menu.Items.Add(posMenu);
        menu.Items.Add(CreateMenuItem("设置", SettingsIconGeometry, itemStyle, (_, _) => Dispatcher.BeginInvoke(new Action(OpenSettings))));
        menu.Items.Add(new Separator { Style = separatorStyle });
        menu.Items.Add(CreateMenuItem("重启程序", RestartIconGeometry, itemStyle, (_, _) => RestartApp()));
        menu.Items.Add(CreateMenuItem("退出程序", ExitIconGeometry, itemStyle, (_, _) => _mainWindow?.ExitApp()));

        menu.Opened += (_, _) =>
        {
            bool standby = _mainWindow?.IsInStandby == true;
            toggleLabel.Text = standby
                ? "等待小屏连接"
                : "显隐主窗口";
            toggleItem.IsEnabled = !standby;
            posMenu.IsEnabled = !standby;
        };

        menu.Closed += (_, _) => HideTrayMenuHostWindow();

        if (_trayMenu != null)
            _trayMenu.IsOpen = false;

        _trayMenu = menu;
    }

    private MenuItem CreateMenuItem(string text, string geometryData, Style itemStyle, RoutedEventHandler? onClick = null)
    {
        return CreateMenuItem(text, geometryData, itemStyle, onClick, out _);
    }

    private MenuItem CreateMenuItem(string text, string geometryData, Style itemStyle, RoutedEventHandler? onClick, out TextBlock label)
    {
        MenuItem item = new()
        {
            Style = itemStyle,
            Header = CreateMenuHeader(text, geometryData, out label)
        };
        if (onClick != null)
            item.Click += onClick;

        return item;
    }

    private static UIElement CreateMenuHeader(string text, string geometryData, out TextBlock label)
    {
        Grid header = new();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        UIElement icon = CreateMenuIcon(geometryData);
        Grid.SetColumn(icon, 0);
        header.Children.Add(icon);

        label = new TextBlock
        {
            Text = text,
            Margin = new Thickness(6, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "TrayMenuText");
        Grid.SetColumn(label, 1);
        header.Children.Add(label);

        return header;
    }

    private static UIElement CreateMenuIcon(string geometryData)
    {
        Grid iconContainer = new()
        {
            Width = 18,
            Height = 18,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        Shapes.Path path = new()
        {
            Data = Geometry.Parse(geometryData),
            Stretch = Stretch.Uniform,
            Width = 15,
            Height = 15,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        path.SetResourceReference(Shapes.Shape.FillProperty, "TrayMenuText");
        iconContainer.Children.Add(path);

        return iconContainer;
    }

    /// <summary>
    /// 从 .ico 文件加载托盘图标，若不存在则使用默认图标
    /// </summary>
    private static Drawing.Icon CreateTrayIcon()
    {
        try
        {
            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "MagicCenterHub.ico");
            if (File.Exists(iconPath))
                return new Drawing.Icon(iconPath, 32, 32);
        }
        catch
        {
            // 加载失败，使用默认图标
        }
        return Drawing.SystemIcons.Application;
    }

    private void ToggleWindow()
    {
        if (_mainWindow == null || _mainWindow.IsInStandby)
            return;

        if (_mainWindow.IsVisible)
            _mainWindow.Hide();
        else
            _mainWindow.Show();
    }

    private void OpenSettings()
    {
        if (_mainWindow == null) return;
        SettingsWindow settingsWindow = new SettingsWindow(_mainWindow.Settings,
            onSaved: newSettings =>
            {
                _mainWindow.ApplySettings(newSettings);
                UpdateHudMonitoring(newSettings);
            },
            onPresetsChanged: () => RefreshTrayMenu(),
            onLedModeTest: mode => _mainWindow.ViewModel.SetLedMode(mode));
        settingsWindow.Show();
    }

    /// <summary>
    /// 重启应用程序
    /// </summary>
    private void RestartApp()
    {
        _restartRequested = true;
        _mainWindow?.ExitApp();
    }

    /// <summary>
    /// 在鼠标当前位置显示托盘右键菜单
    /// </summary>
    public void ShowTrayMenu()
    {
        if (_trayMenu == null)
            return;

        // 立刻将不可见锚点窗口设为前台，拿到右键触发瞬间的前台权限并让任务栏/溢出面板完成失活
        Window host = EnsureTrayMenuHostWindow();
        PositionHostAtCursor(host);
        if (!host.IsVisible)
            host.Show();

        nint hostHandle = new WindowInteropHelper(host).EnsureHandle();
        NativeMethods.SetForegroundWindow(hostHandle);
        host.Activate();

        int requestVersion = ++_trayMenuRequestVersion;
        // 延后到下一个输入调度周期再打开菜单，避开 WM_RBUTTONUP 尾消息与首次建窗焦点竞态
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (requestVersion != _trayMenuRequestVersion || _trayMenu == null)
                return;

            PositionHostAtCursor(host);
            if (!host.IsVisible)
                host.Show();

            NativeMethods.SetForegroundWindow(hostHandle);
            host.Activate();

            if (_trayMenu.IsOpen)
                _trayMenu.IsOpen = false;

            _trayMenu.PlacementTarget = host;
            _trayMenu.HorizontalOffset = 0;
            _trayMenu.VerticalOffset = 0;
            _trayMenu.Placement = PlacementMode.MousePoint;
            _trayMenu.IsOpen = true;
        }));
    }

    private Window EnsureTrayMenuHostWindow()
    {
        if (_trayMenuHostWindow != null)
            return _trayMenuHostWindow;

        Window host = new()
        {
            Width = 1,
            Height = 1,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = true,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Topmost = true,
            IsHitTestVisible = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };

        host.SourceInitialized += (_, _) =>
        {
            nint handle = new WindowInteropHelper(host).Handle;
            if (handle == 0)
                return;

            int exStyle = NativeMethods.GetWindowLong(handle, GwlExStyle);
            NativeMethods.SetWindowLong(handle, GwlExStyle, exStyle | WsExToolWindow);
        };

        host.Deactivated += (_, _) =>
        {
            if (_trayMenu?.IsOpen == true)
                _trayMenu.IsOpen = false;
        };

        _trayMenuHostWindow = host;

        return host;
    }

    private static void PositionHostAtCursor(Window host)
    {
        Drawing.Point cursor = WinForms.Cursor.Position;
        DpiScale dpi = VisualTreeHelper.GetDpi(host);
        host.Left = cursor.X / dpi.DpiScaleX;
        host.Top = cursor.Y / dpi.DpiScaleY;
    }

    private void HideTrayMenuHostWindow()
    {
        if (_trayMenu?.IsOpen != true && _trayMenuHostWindow?.IsVisible == true)
            _trayMenuHostWindow.Hide();
    }

    private static void RegisterStartup()
    {
        try
        {
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegRunKey, true);
            key?.SetValue(AppName, exePath);
        }
        catch { }
    }

    private static void UnregisterStartup()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegRunKey, true);
            key?.DeleteValue(AppName, false);
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ThemeService.StopSystemThemeTracking();
        _hudMonitor?.Dispose();
        _hudCursor.Dispose();
        _trayMenuHostWindow?.Close();
        _trayMenuHostWindow = null;
        _trayIcon?.Dispose();
        _hudTaskbar.Dispose();
        if (_ownsMutex)
            _mutex?.ReleaseMutex();

        _mutex?.Dispose();
        base.OnExit(e);

        if (_restartRequested && Environment.ProcessPath is string exePath)
        {
            try
            {
                Process.Start(exePath);
            }
            catch { }
        }
    }
}

/// <summary>
/// P/Invoke 方法声明
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>
    /// 将指定窗口带到前台并激活
    /// </summary>
    [System.Runtime.InteropServices.LibraryImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(IntPtr hWnd);

    /// <summary>
    /// 读取窗口样式标志
    /// </summary>
    [System.Runtime.InteropServices.LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    public static partial int GetWindowLong(IntPtr hWnd, int nIndex);

    /// <summary>
    /// 更新窗口样式标志
    /// </summary>
    [System.Runtime.InteropServices.LibraryImport("user32.dll", EntryPoint = "SetWindowLongW")]
    public static partial int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}