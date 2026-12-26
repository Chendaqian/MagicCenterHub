using System.Runtime.InteropServices;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub.Services;

/// <summary>
/// 在应用运行期间隐藏 HUD 的副屏任务栏，并在关闭功能时恢复。
/// </summary>
internal sealed class HudTaskbarService : IDisposable
{
    private const string SecondaryTaskbarClass = "Shell_SecondaryTrayWnd";
    private const int HideWindow = 0;
    private const int ShowWindowWithoutActivation = 8;

    private (nint Handle, uint ProcessId) _hiddenTaskbar;
    private bool _restoreOnExit;
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromSeconds(3) };
    private WinForms.Screen? _screen;

    internal HudTaskbarService()
    {
        _watch.Tick += OnTick;
    }

    private void OnTick(object? sender, EventArgs args)
    {
        // Explorer 重启或任务栏重新显示时才重新查找窗口。
        if (_hiddenTaskbar.Handle == 0 || IsWindowVisible(_hiddenTaskbar.Handle) ||
            GetWindowIdentity(_hiddenTaskbar.Handle) != _hiddenTaskbar)
            Refresh(_screen, _restoreOnExit);
    }

    public bool HasHiddenTaskbar(WinForms.Screen screen)
    {
        return IsOnScreen(_hiddenTaskbar.Handle, screen) &&
            IsSameSecondaryTaskbar(_hiddenTaskbar) &&
            !IsWindowVisible(_hiddenTaskbar.Handle);
    }

    public void Dispose()
    {
        _watch.Stop();
        _watch.Tick -= OnTick;
        if (_restoreOnExit)
        {
            Restore();
            return;
        }

        if (IsSameSecondaryTaskbar(_hiddenTaskbar) && IsWindowVisible(_hiddenTaskbar.Handle))
            ShowWindowAsync(_hiddenTaskbar.Handle, HideWindow);

        _hiddenTaskbar = default;
    }

    public void Refresh(WinForms.Screen? hudScreen, bool restoreOnExit = false)
    {
        _screen = hudScreen;
        _watch.IsEnabled = hudScreen is { Primary: false };
        _restoreOnExit = restoreOnExit;

        nint handle = 0;
        if (hudScreen is { Primary: false })
        {
            while ((handle = FindWindowEx(0, handle, SecondaryTaskbarClass, null)) != 0)
            {
                if (IsOnScreen(handle, hudScreen))
                    break;
            }
        }

        (nint Handle, uint ProcessId) taskbar = GetWindowIdentity(handle);
        if (_hiddenTaskbar != taskbar)
            Restore();

        if (taskbar.ProcessId == 0)
            return;

        if (!IsWindowVisible(handle) || ShowWindowAsync(handle, HideWindow))
            _hiddenTaskbar = taskbar;
    }

    private void Restore()
    {
        if (IsSameSecondaryTaskbar(_hiddenTaskbar))
            ShowWindowAsync(_hiddenTaskbar.Handle, ShowWindowWithoutActivation);

        _hiddenTaskbar = default;
    }

    private static bool IsOnScreen(nint handle, WinForms.Screen screen)
    {
        return !screen.Primary && handle != 0 && MonitorFromWindow(handle, 0) != 0 &&
            string.Equals(WinForms.Screen.FromHandle(handle).DeviceName, screen.DeviceName,
                StringComparison.OrdinalIgnoreCase);
    }

    private static (nint Handle, uint ProcessId) GetWindowIdentity(nint handle)
    {
        if (handle == 0 || GetWindowThreadProcessId(handle, out uint processId) == 0)
            return default;

        return (handle, processId);
    }

    private static bool IsSameSecondaryTaskbar((nint Handle, uint ProcessId) taskbar)
    {
        if (taskbar.Handle == 0 || GetWindowIdentity(taskbar.Handle) != taskbar)
            return false;

        nint handle = 0;
        while ((handle = FindWindowEx(0, handle, SecondaryTaskbarClass, null)) != 0)
        {
            if (handle == taskbar.Handle)
                return true;
        }

        return false;
    }

    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint childAfter, string className, string? windowName);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint handle, uint flags);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint handle, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindowAsync(nint handle, int command);
}