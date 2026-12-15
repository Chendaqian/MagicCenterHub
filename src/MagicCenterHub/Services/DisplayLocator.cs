using System.Drawing;
using System.Runtime.InteropServices;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub.Services;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeRect(int Left, int Top, int Right, int Bottom);

/// <summary>
/// 根据 Windows 显示设备名称查找对应屏幕。
/// </summary>
internal static class DisplayLocator
{
    private const string HudDisplayName = "Lenovo MagicBay HUD";
    private const uint DisplayDeviceAttachedToDesktop = 0x00000001;

    internal static WinForms.Screen? FindHudScreen() => FindScreen(HudDisplayName);

    private static WinForms.Screen? FindScreen(string displayName)
    {
        for (uint adapterIndex = 0; ; adapterIndex++)
        {
            DisplayDevice adapter = DisplayDevice.Create();
            if (!EnumDisplayDevices(null, adapterIndex, ref adapter, 0))
                break;

            if ((adapter.StateFlags & DisplayDeviceAttachedToDesktop) == 0)
                continue;

            if (ContainsName(adapter.DeviceString, displayName) ||
                HasMatchingMonitor(adapter.DeviceName, displayName))
            {
                WinForms.Screen? match = GetScreens().FirstOrDefault(screen =>
                    string.Equals(screen.DeviceName, adapter.DeviceName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    return match;
            }
        }

        return null;
    }

    internal static List<WinForms.Screen> GetScreens()
    {
        // 热插拔后 AllScreens 可能仍保留上一次的设备编号和坐标。
        List<WinForms.Screen> screens = new(2);
        bool AddScreen(nint monitor, nint dc, in NativeRect bounds, nint data)
        {
            Point center = new((bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2);
            screens.Add(WinForms.Screen.FromPoint(center));

            return true;
        }

        EnumDisplayMonitors(0, 0, AddScreen, 0);

        return screens;
    }

    private delegate bool MonitorEnumProc(nint monitor, nint dc, in NativeRect bounds, nint data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorEnumProc callback, nint data);

    private static bool HasMatchingMonitor(string adapterName, string displayName)
    {
        for (uint monitorIndex = 0; ; monitorIndex++)
        {
            DisplayDevice monitor = DisplayDevice.Create();
            if (!EnumDisplayDevices(adapterName, monitorIndex, ref monitor, 0))
                return false;

            if (ContainsName(monitor.DeviceString, displayName))
                return true;
        }
    }

    private static bool ContainsName(string value, string displayName)
    {
        return value.Contains(displayName, StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(
        string? deviceName,
        uint deviceIndex,
        ref DisplayDevice displayDevice,
        uint flags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public uint Size;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;

        public uint StateFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceId;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;

        public static DisplayDevice Create()
        {
            return new DisplayDevice
            {
                Size = (uint)Marshal.SizeOf<DisplayDevice>(),
                DeviceName = string.Empty,
                DeviceString = string.Empty,
                DeviceId = string.Empty,
                DeviceKey = string.Empty
            };
        }
    }
}