using MagicCenterHub.Models;
using Microsoft.Win32;
using System.Diagnostics;
using System.Windows.Threading;

namespace MagicCenterHub.Services;

/// <summary>
/// 在后台串行采集硬件数据，并在界面线程发布快照。
/// </summary>
public sealed class HardwareMonitorService : IDisposable
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private PeriodicTimer? _timer;
    private Task? _worker;
    private int _restartRequested;

    public event Action<HardwareData>? DataUpdated;

    public void Start(int intervalMs = 3000)
    {
        if (_timer != null)
            return;

        PeriodicTimer timer = new(TimeSpan.FromMilliseconds(Math.Max(500, intervalMs)));
        _timer = timer;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        _worker = Task.Run(() => PollAsync(timer));
    }

    public void UpdateInterval(int intervalMs)
    {
        if (_timer != null)
            _timer.Period = TimeSpan.FromMilliseconds(Math.Max(500, intervalMs));
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs args)
    {
        if (args.Mode == PowerModes.Resume)
            Interlocked.Exchange(ref _restartRequested, 1);
    }

    private async Task PollAsync(PeriodicTimer timer)
    {
        LibreHardwareProvider? provider = null;
        try
        {
            do
            {
                HardwareData snapshot;
                try
                {
                    if (Interlocked.Exchange(ref _restartRequested, 0) != 0)
                    {
                        provider?.Dispose();
                        provider = null;
                    }
                    provider ??= new LibreHardwareProvider();
                    snapshot = provider.Read();
                }
                catch (Exception error)
                {
                    Trace.TraceWarning($"硬件采集失败：{error.Message}");
                    snapshot = new HardwareData();
                }

                _ = _dispatcher.InvokeAsync(() =>
                {
                    if (_timer == timer)
                        DataUpdated?.Invoke(snapshot);
                });
            }
            while (await timer.WaitForNextTickAsync());
        }
        finally
        {
            provider?.Dispose();
        }
    }

    public void Dispose()
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _timer?.Dispose();
        _timer = null;
        _worker?.GetAwaiter().GetResult();
    }
}