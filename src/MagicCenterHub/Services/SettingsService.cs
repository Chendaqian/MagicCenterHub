using MagicCenterHub.Models;
using System.IO;
using System.Text.Json;

namespace MagicCenterHub.Services;

/// <summary>
/// 同目录原子替换配置，保留最近一次可读取的备份
/// </summary>
public static class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MagicCenterHub", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public static Settings Load() => Load(SettingsPath);

    internal static Settings Load(string path) =>
        Read(path) ?? Read(path + ".bak") ?? new Settings();

    private static Settings? Read(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            Settings? settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonOptions);

            return settings == null ? null : SettingsValidator.Normalize(settings);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            AppLog.Warn($"读取配置失败 {path}：{error.Message}");

            return null;
        }
    }

    public static bool Save(Settings settings) => Save(settings, out _);

    internal static bool Save(Settings settings, out string error) => Save(settings, SettingsPath, out error);

    internal static bool Save(Settings settings, string path, out string error)
    {
        if (SettingsValidator.GetError(settings) is string message)
        {
            error = message;

            return false;
        }

        string temp = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            if (File.Exists(path))
            {
                // 主文件损坏时，不能用它覆盖可用备份。
                string? backup = Read(path) != null ? path + ".bak" : null;
                File.Replace(temp, path, backup);
            }
            else
                File.Move(temp, path);

            error = string.Empty;

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            error = $"保存配置失败：{exception.Message}";
            AppLog.Warn(error);

            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                AppLog.Warn($"清理临时配置失败：{exception.Message}");
            }
        }
    }
}