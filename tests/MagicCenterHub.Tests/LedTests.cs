using MagicCenterHub.Effects;
using MagicCenterHub.Models;
using MagicCenterHub.Services;
using MagicCenterHub.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Windows.Media;
using System.Windows.Threading;

namespace MagicCenterHub.Tests;

[TestClass]
public class LedTests
{
    [TestMethod]
    public void SosHasThreeShortThreeLongThreeShortPulses()
    {
        ILedEffect sos = LedEffectFactory.Create(LedMode.Sos);
        int[] expected = [200, 200, 200, 200, 200, 600, 600, 200, 600, 200, 600, 600, 200, 200, 200, 200, 200, 1000];
        long start = 0;
        bool on = true;
        foreach (int duration in expected)
        {
            Assert.AreEqual(on, sos.Update(start).Red.R > 0, $"t={start}");
            start += duration;
            Assert.AreEqual(on, sos.Update(start - 1).Red.R > 0, $"t={start - 1}");
            on = !on;
        }
        Assert.IsTrue(sos.Update(start).Red.R > 0);
    }

    [TestMethod]
    public void InvalidHookDoesNotChangeTheCurrentMode()
    {
        using MainViewModel vm = new(new Settings());
        vm.SetLedVisible(true);
        vm.SetLedMode(LedMode.GreenOn);
        vm.HandleHookMessage(new HookMessage { LedMode = 99 });

        Assert.AreEqual(Color.FromRgb(0, 192, 0), vm.LedGreen);
        Assert.AreEqual(Colors.Black, vm.LedRed);
    }

    [TestMethod]
    public void EveryEffectSchedulesValidBoundaries()
    {
        Assert.AreEqual(20, Enum.GetValues<LedMode>().Length);
        foreach (LedMode mode in Enum.GetValues<LedMode>())
        {
            ILedEffect effect = LedEffectFactory.Create(mode);
            bool steady = mode is LedMode.BothOff or LedMode.GreenOn or LedMode.RedOn or LedMode.YellowOn or LedMode.BothOn;
            long elapsed = 0;
            while (elapsed < 15_000)
            {
                LedColor frame = effect.Update(elapsed);
                int? delay = effect.NextUpdateMs(elapsed);
                if (steady)
                {
                    Assert.IsNull(delay);
                    Assert.AreEqual(frame, effect.Update(50_000));
                    break;
                }
                Assert.IsTrue(delay > 0, $"{mode} at {elapsed}");
                if (mode is LedMode.Heartbeat or LedMode.Sos or LedMode.HelloMorse or LedMode.PoliceAlt or
                    LedMode.BothFlash or LedMode.GreenFlash or LedMode.RedFlash or LedMode.YellowFlash or LedMode.StrobeChase)
                {
                    Assert.AreEqual(frame, effect.Update(elapsed + delay.Value - 1));
                    Assert.AreNotEqual(frame, effect.Update(elapsed + delay.Value));
                }
                elapsed += delay.Value;
            }
        }
    }

    [TestMethod]
    [DataRow(LedMode.BothOff, 1)]
    [DataRow(LedMode.GreenOn, 1)]
    [DataRow(LedMode.GreenFlash, 20)]
    [DataRow(LedMode.Taichi, 300)]
    public void TenSecondFrameCount(LedMode mode, int expected)
    {
        ILedEffect effect = LedEffectFactory.Create(mode);
        int updates = 0;
        for (long tick = 0; tick < 10000; tick += effect.NextUpdateMs(tick) ?? 10000)
            updates++;

        Assert.AreEqual(expected, updates);
    }

    [TestMethod]
    public void SettingsChangesCancelAndRearmIdleWhilePaused()
    {
        Settings settings = new() { LedIdleRestoreSeconds = 1 };
        using LedController led = new(settings, _ => { });
        led.SetVisible(true);
        led.SetMode(LedMode.RedOn);
        Assert.IsTrue(led.IsScheduled);
        led.ApplySettings(settings with { LedIdleRestoreSeconds = 0 });
        Assert.IsFalse(led.IsScheduled);
        led.Pause();
        led.ApplySettings(settings);
        Assert.IsFalse(led.IsScheduled);
        led.Resume();
        Assert.IsTrue(led.IsScheduled);
        led.Pause();
        led.Pause();
        led.Resume();
        Assert.IsTrue(led.IsScheduled);
        Assert.AreEqual(LedMode.RedOn, led.Mode);
    }

    [TestMethod]
    public void HookDuringStandbyIsAppliedOnlyOnResume()
    {
        int updates = 0;
        Settings settings = new() { LedIdleRestoreSeconds = 0 };
        using LedController led = new(settings, _ => updates++);
        led.Pause();
        led.SetVisible(true);
        led.SetMode(LedMode.GreenFlash);
        led.Pause();
        Assert.IsFalse(led.IsScheduled);
        Assert.AreEqual(0, updates);
        led.Resume();
        led.Resume();
        Assert.IsTrue(led.IsScheduled);
        Assert.AreEqual(1, updates);
        led.SetVisible(false);
        Assert.IsFalse(led.IsScheduled);
        led.ApplySettings(settings with { LedIdleRestoreSeconds = int.MaxValue });
        Assert.IsTrue(led.IsScheduled);
    }

    [TestMethod]
    public void TrayHidesFramesButKeepsIdleRestore()
    {
        Settings settings = new() { DefaultLedMode = 5, LedIdleRestoreSeconds = 1 };
        int frames = 0;
        using LedController led = new(settings, _ => frames++);
        led.SetVisible(true);
        Assert.IsFalse(led.IsScheduled);
        led.SetMode(LedMode.Taichi);
        led.SetVisible(false);
        Assert.IsTrue(led.IsScheduled);
        int before = frames;
        DispatcherFrame loop = new();
        DispatcherTimer guard = new() { Interval = TimeSpan.FromMilliseconds(1500) };
        guard.Tick += (_, _) => loop.Continue = false;
        guard.Start();
        try
        {
            Dispatcher.PushFrame(loop);
        }
        finally
        {
            guard.Stop();
        }
        Assert.AreEqual(before, frames);
        Assert.AreEqual(LedMode.GreenOn, led.Mode);
        Assert.IsFalse(led.IsScheduled);
        led.SetVisible(true);
        Assert.AreEqual(before + 1, frames);
    }
}
