using System.Diagnostics;
using System.IO;
using System.Windows;

namespace MagicCenterHub.Services;

/// <summary>
/// 将运行警告写入本地日志，保留当前文件和一份轮换文件
/// </summary>
internal static class AppLog
{
    private static readonly object Gate = new();

    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MagicCenterHub");

    internal static void Warn(string message)
    {
        Trace.TraceWarning(message);
        if (Application.Current is not App)
            return;

        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                string path = Path.Combine(DirectoryPath, "warnings.log");
                if (File.Exists(path) && new FileInfo(path).Length >= 512 * 1024)
                    File.Move(path, path + ".1", true);

                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning($"写入运行日志失败：{error.Message}");
            }
        }
    }
}