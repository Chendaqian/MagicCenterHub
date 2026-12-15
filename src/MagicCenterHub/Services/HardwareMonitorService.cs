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
    private volatile PeriodicTimer? _timer;
    private Task _worker = Task.CompletedTask;
    private int _restartRequested;

    public event Action<HardwareData>? DataUpdated;

    public void Start(int intervalMs = 3000)
    {
        if (_timer != null)
            return;

        PeriodicTimer timer = new(TimeSpan.FromMilliseconds(Math.Max(500, intervalMs)));
        _timer = timer;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        // 等上一轮释放传感器后再采集，避免快速插拔时同时打开两个 Computer。
        Task previousWorker = _worker;
        _worker = Task.Run(async () =>
        {
            await previousWorker;
            if (_timer == timer)
                await PollAsync(timer);
        });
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
            try
            {
                provider?.Dispose();
            }
            catch (Exception error)
            {
                Trace.TraceWarning($"释放硬件传感器失败：{error.Message}");
            }
        }
    }

    public void Stop()
    {
        if (_timer == null)
            return;

        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _timer.Dispose();
        _timer = null;
    }

    public void Dispose()
    {
        Stop();
        _worker.GetAwaiter().GetResult();
    }
}