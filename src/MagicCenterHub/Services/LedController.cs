using MagicCenterHub.Effects;
using MagicCenterHub.Models;
using System.Diagnostics;
using System.Windows.Threading;

namespace MagicCenterHub.Services;

/// <summary>
/// 统一调度下一帧和空闲恢复，待机时冻结计时，托盘隐藏时只保留空闲恢复
/// </summary>
internal sealed class LedController : IDisposable
{
    private Settings _settings;
    private readonly Action<LedColor> _show;
    private readonly Stopwatch _elapsed = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer = new();
    private ILedEffect _effect;
    private long _nextDueMs;
    private bool _visible;
    private bool _temporary;
    private bool _disposed;

    internal LedMode Mode { get; private set; }

    internal bool IsScheduled => _timer.IsEnabled;

    internal LedController(Settings settings, Action<LedColor> show)
    {
        _settings = settings;
        _show = show;
        Mode = (LedMode)settings.DefaultLedMode;
        _effect = LedEffectFactory.Create(Mode);
        _timer.Tick += OnTick;
    }

    internal void SetMode(LedMode mode)
    {
        if ((int)mode is < 0 or > 19 || _disposed)
            return;

        ChangeMode(mode, true);
        Refresh();
    }

    private void ChangeMode(LedMode mode, bool temporary)
    {
        Mode = mode;
        _temporary = temporary;
        _effect = LedEffectFactory.Create(mode);
        if (_elapsed.IsRunning)
            _elapsed.Restart();
        else
            _elapsed.Reset();
    }

    internal void ApplySettings(Settings settings)
    {
        _settings = settings;
        if (!_temporary && (int)Mode != _settings.DefaultLedMode)
            ChangeMode((LedMode)_settings.DefaultLedMode, false);

        Refresh();
    }

    internal void SetVisible(bool visible)
    {
        if (_visible == visible)
            return;

        _visible = visible;
        Refresh();
    }

    internal void Pause()
    {
        _elapsed.Stop();
        _timer.Stop();
    }

    internal void Resume()
    {
        if (_elapsed.IsRunning || _disposed)
            return;

        _elapsed.Start();
        Refresh();
    }

    private void OnTick(object? sender, EventArgs args)
    {
        // 系统计时器可能略早唤醒，等到目标帧再更新颜色。
        long remaining = _nextDueMs - _elapsed.ElapsedMilliseconds;
        if (remaining > 0)
        {
            _timer.Interval = TimeSpan.FromMilliseconds(remaining);
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        _timer.Stop();
        if (!_elapsed.IsRunning || _disposed)
            return;

        long elapsed = _elapsed.ElapsedMilliseconds;
        long? delay = null;
        if (_temporary && _settings.LedIdleRestoreSeconds > 0)
        {
            long remaining = _settings.LedIdleRestoreSeconds * 1000L - elapsed;
            if (remaining <= 0)
            {
                ChangeMode((LedMode)_settings.DefaultLedMode, false);
                elapsed = 0;
            }
            else
                delay = remaining;
        }

        if (_visible)
        {
            _show(_effect.Update(elapsed));
            if (_effect.NextUpdateMs(elapsed) is int next)
                delay = Math.Min(next, delay ?? int.MaxValue);
        }

        if (delay.HasValue)
        {
            long interval = Math.Min(delay.Value, int.MaxValue);
            _nextDueMs = elapsed + interval;
            _timer.Interval = TimeSpan.FromMilliseconds(interval);
            _timer.Start();
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Pause();
        _timer.Tick -= OnTick;
    }
}