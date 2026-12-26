using MagicCenterHub.Models;
using MagicCenterHub.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;
using System.Windows.Shell;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub;

/// <summary>
/// 应用程序入口：单实例、托盘图标、开机自启
/// </summary>
public partial class App : Application
{
    private const string AppName = "MagicCenterHub";
    private const string RegRunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private readonly HudTaskbarService _hudTaskbar = new();
    private readonly HudCursorGuard _hudCursor = new();
    private HudDisplayMonitor? _hudMonitor;
    private bool _restartRequested;
    private MainWindow? _mainWindow;
    private TrayMenuService? _tray;
    private SettingsWindow? _settingsWindow;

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
        _tray = new TrayMenuService(_mainWindow, OpenSettings, RestartApp);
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

    private void OpenSettings()
    {
        if (_mainWindow == null)
            return;
        if (_settingsWindow != null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(_mainWindow.Settings,
            onSaved: newSettings =>
            {
                _mainWindow.ApplySettings(newSettings);
                UpdateHudMonitoring(newSettings);
            },
            onPresetsChanged: () => _tray?.RefreshTrayMenu(),
            onLedModeTest: mode => _mainWindow.ViewModel.SetLedMode(mode));
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    /// <summary>
    /// 重启应用程序
    /// </summary>
    private void RestartApp()
    {
        _restartRequested = true;
        _mainWindow?.ExitApp();
    }

    public void ShowTrayMenu() => _tray?.ShowTrayMenu();

    private static void RegisterStartup()
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegRunKey);
            key.SetValue(AppName, $"\"{Environment.ProcessPath}\"");
        }
        catch (Exception error)
        {
            AppLog.Warn($"注册开机启动失败：{error.Message}");
        }
    }

    private static void UnregisterStartup()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegRunKey, true);
            key?.DeleteValue(AppName, false);
        }
        catch (Exception error)
        {
            AppLog.Warn($"取消开机启动失败：{error.Message}");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ThemeService.StopSystemThemeTracking();
        _hudMonitor?.Dispose();
        _hudCursor.Dispose();
        _tray?.Dispose();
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
            catch (Exception error)
            {
                AppLog.Warn($"重启应用失败：{error.Message}");
            }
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
