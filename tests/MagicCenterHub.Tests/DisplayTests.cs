using MagicCenterHub.Models;
using MagicCenterHub.Services;
using MagicCenterHub.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Drawing;
using System.Windows.Media;

namespace MagicCenterHub.Tests;

[TestClass]
public class DisplayTests
{
    [TestMethod]
    public void HudAndTopCornersAreBlockedWithoutTrappingOtherScreens()
    {
        Rectangle hud = new(248, -280, 1424, 280);
        Rectangle[] allowed = [new(0, 0, 1920, 1080), new(-1280, -200, 1280, 1024)];
        Assert.IsTrue(HudCursorGuard.ShouldBlock(new Point(1000, -1), hud, allowed));
        Assert.IsTrue(HudCursorGuard.ShouldBlock(new Point(1919, -2), hud, allowed));
        Assert.IsFalse(HudCursorGuard.ShouldBlock(new Point(0, 0), hud, allowed));
        Assert.IsFalse(HudCursorGuard.ShouldBlock(new Point(-1, -100), hud, allowed));
        Assert.AreEqual(new Point(1919, 0), HudCursorGuard.NearestPoint(new Point(1919, -2), allowed));
        Assert.IsFalse(HudCursorGuard.ShouldBlock(new Point(1000, -1), hud, []));
    }

    [TestMethod]
    [DataRow(1.0, 1)]
    [DataRow(1.25, 1)]
    [DataRow(1.5, 2)]
    [DataRow(2.0, 2)]
    public void ScaledHudNeverOverflowsBottom(double scale, int overhang)
    {
        Rectangle hud = new(-1700, -280, 1424, 280);
        Rectangle bounds = WindowPlacement.CalculateHudBounds(hud, new System.Windows.Size(1426, 280),
            new Matrix(scale, 0, 0, scale, 0, 0));
        Assert.AreEqual(hud.Left - overhang, bounds.Left);
        Assert.AreEqual(hud.Right + overhang, bounds.Right);
        Assert.AreEqual(hud.Bottom, bounds.Bottom);
    }

    [TestMethod]
    public void MissingSensorsClearDataAndThresholdsApplyImmediately()
    {
        using MainViewModel vm = new(new Settings());
        vm.UpdateHardwareData(new HardwareData { CpuUsageValid = true, CpuUsage = 50, BatteryValid = true, BatteryWatt = 42 });
        Assert.AreEqual(ThemeService.CurrentPalette.Warning, ((SolidColorBrush)vm.CpuUsageColor).Color);
        vm.ApplySettings(new Settings { ColorThresholds = new() { UsageGreen = 55 } });
        Assert.AreEqual(ThemeService.CurrentPalette.Healthy, ((SolidColorBrush)vm.CpuUsageColor).Color);
        vm.UpdateHardwareData(new HardwareData { CpuUsageValid = true, CpuUsage = 80 });
        Assert.AreEqual(ThemeService.CurrentPalette.Critical, ((SolidColorBrush)vm.CpuUsageColor).Color);
        vm.UpdateHardwareData(new HardwareData());
        Assert.AreEqual("N/A", vm.BatteryText);
        Assert.AreEqual("N/A", vm.CpuUsageText);
        Assert.AreEqual(0d, vm.CpuUsagePercent);
        Assert.AreEqual(System.Windows.Media.Brushes.Transparent, vm.CpuUsageBarColor);
    }
}
