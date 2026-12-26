using Microsoft.Win32;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub.Services;

/// <summary>
/// 优先响应显示设置和唤醒事件，低频轮询兜底
/// </summary>
internal sealed class HudDisplayMonitor : IDisposable
{
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly Action<WinForms.Screen?, bool> _apply;
    private WinForms.Screen? _screen;

    public HudDisplayMonitor(Action<WinForms.Screen?, bool> apply)
    {
        _apply = apply;
        _poll.Tick += (_, _) => Check();
        _debounce.Tick += (_, _) => Check(confirm: true);
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled && !_poll.IsEnabled)
        {
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            _poll.Start();
        }
        else if (!enabled)
        {
            Stop();
        }

        // 启动和用户应用设置时立即生效。
        Apply(DisplayLocator.FindHudScreen());
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs args)
    {
        _ = _poll.Dispatcher.InvokeAsync(() => Check(force: true));
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs args)
    {
        if (args.Mode == PowerModes.Resume)
            _ = _poll.Dispatcher.InvokeAsync(() => Check(force: true));
    }

    private void Check(bool confirm = false, bool force = false)
    {
        if (!_poll.IsEnabled)
            return;

        WinForms.Screen? screen = DisplayLocator.FindHudScreen();
        if ((screen == null) != (_screen == null) && !confirm)
        {
            if (!_debounce.IsEnabled)
                _debounce.Start();

            return;
        }

        if (!force && !_debounce.IsEnabled && screen?.DeviceName == _screen?.DeviceName &&
            screen?.Bounds == _screen?.Bounds && screen?.Primary == _screen?.Primary)
            return;

        Apply(screen);
    }

    private void Apply(WinForms.Screen? screen)
    {
        // 快速重插时可能只观察到设备编号或布局变化。
        bool layoutChanged = screen != null && (_debounce.IsEnabled ||
            screen.DeviceName != _screen?.DeviceName || screen.Bounds != _screen?.Bounds);
        _debounce.Stop();
        _screen = screen;
        _apply(screen, layoutChanged);
    }

    private void Stop()
    {
        if (!_poll.IsEnabled)
            return;

        _debounce.Stop();
        _poll.Stop();
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
    }

    public void Dispose()
    {
        Stop();
    }
}