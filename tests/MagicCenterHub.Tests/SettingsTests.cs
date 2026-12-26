using MagicCenterHub.Models;
using MagicCenterHub.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace MagicCenterHub.Tests;

[TestClass]
public class SettingsTests
{
    private readonly string _directory = Directory.CreateTempSubdirectory("MagicCenterHub.Tests-").FullName;
    private string FilePath => Path.Combine(_directory, "settings.json");

    [TestCleanup]
    public void Cleanup()
    {
        foreach (string file in Directory.GetFiles(_directory))
            File.Delete(file);
        Directory.Delete(_directory);
    }

    [TestMethod]
    public void MissingOrBrokenSettingsFallBackToDefaults()
    {
        Assert.AreEqual(17, SettingsService.Load(FilePath).DefaultLedMode);
        File.WriteAllText(FilePath, "{");
        Assert.AreEqual(3000, SettingsService.Load(FilePath).PollIntervalMs);
    }

    [TestMethod]
    public void OldAndNullFieldsKeepOtherValues()
    {
        File.WriteAllText(FilePath, """
            {"WindowLeft":-2700,"WindowTop":-60,"ColorThresholds":null,"PositionPresets":null,
             "Theme":null,"PanelOrder":null,"DefaultLedMode":99,"PollIntervalMs":1,
             "CpuMaxTempC":0,"GpuMaxTempC":93,"LedIdleRestoreSeconds":-1}
            """);
        Settings settings = SettingsService.Load(FilePath);
        Assert.AreEqual(-2700d, settings.WindowLeft);
        Assert.AreEqual(50d, settings.ColorThresholds.UsageGreen);
        Assert.AreEqual(0, settings.PositionPresets.Count);
        Assert.AreEqual(4, settings.PanelOrder.Count);
        Assert.AreEqual("System", settings.Theme);
        Assert.AreEqual(17, settings.DefaultLedMode);
        Assert.AreEqual(3000, settings.PollIntervalMs);
        Assert.AreEqual(100d, settings.CpuMaxTempC);
        Assert.AreEqual(93d, settings.GpuMaxTempC);
        Assert.AreEqual(600, settings.LedIdleRestoreSeconds);
    }

    [TestMethod]
    public void LegacyCamelCaseAndPartialThresholdsArePreserved()
    {
        File.WriteAllText(FilePath, """
            {"defaultLedMode":0,"pollIntervalMs":650,"positionPresets":[null,{"name":"B","left":-12}],
             "colorThresholds":{"usageGreen":45,"tempGreen":85,"tempYellow":70}}
            """);
        Settings settings = SettingsService.Load(FilePath);
        Assert.AreEqual(0, settings.DefaultLedMode);
        Assert.AreEqual(650, settings.PollIntervalMs);
        Assert.AreEqual("B", settings.PositionPresets.Single().Name);
        Assert.AreEqual(45d, settings.ColorThresholds.UsageGreen);
        Assert.AreEqual(60d, settings.ColorThresholds.TempGreen);
    }

    [TestMethod]
    public void SaveAndRecoverWithoutReplacingGoodBackupWithCorruptData()
    {
        Settings settings = new() { PollIntervalMs = 750, LedIdleRestoreSeconds = 0 };
        Assert.IsTrue(SettingsService.Save(settings, FilePath, out string error), error);
        Assert.IsTrue(SettingsService.Save(settings with { PollIntervalMs = 900 }, FilePath, out error), error);
        Assert.AreEqual(900, SettingsService.Load(FilePath).PollIntervalMs);
        Assert.AreEqual(0, SettingsService.Load(FilePath).LedIdleRestoreSeconds);
        File.WriteAllText(FilePath, "{");
        Assert.AreEqual(750, SettingsService.Load(FilePath).PollIntervalMs);
        Assert.IsTrue(SettingsService.Save(new Settings(), FilePath, out error), error);
        File.Delete(FilePath);
        Assert.AreEqual(750, SettingsService.Load(FilePath).PollIntervalMs);
    }

    [TestMethod]
    public void FailedSaveDoesNotChangeFileOrLeaveTemporaryFiles()
    {
        Assert.IsTrue(SettingsService.Save(new Settings(), FilePath, out string error), error);
        using (FileStream locked = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.IsFalse(SettingsService.Save(new Settings { PollIntervalMs = 650 }, FilePath, out error));
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }
        Assert.AreEqual(3000, SettingsService.Load(FilePath).PollIntervalMs);
        Assert.AreEqual(0, Directory.GetFiles(_directory, "*.tmp").Length);
    }

    [TestMethod]
    public void InvalidInputsAreRejectedBeforeWriting()
    {
        Settings[] cases =
        [
            new() { WindowLeft = double.NaN },
            new() { CpuMaxTempC = double.PositiveInfinity },
            new() { GpuMaxTempC = 0 },
            new() { PollIntervalMs = 499 },
            new() { LedIdleRestoreSeconds = -1 },
            new() { ColorThresholds = new() { UsageYellow = 101 } },
            new() { ColorThresholds = new() { TempGreen = 80, TempYellow = 70 } }
        ];
        foreach (Settings settings in cases)
        {
            Assert.IsFalse(SettingsService.Save(settings, FilePath, out string error));
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }
        Assert.IsFalse(File.Exists(FilePath));
    }

    [TestMethod]
    public void PanelOrderCanonicalizesAndCompletesMissingEntries()
    {
        List<string> panels = SettingsValidator.NormalizePanelOrder(["gpu", "bad", "GPU", "disknetwork"]);
        CollectionAssert.AreEqual(new[] { "Gpu", "DiskNetwork", "Cpu", "RamPower" }, panels);
    }
}
