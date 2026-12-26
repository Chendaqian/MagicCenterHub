using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub.Services;

/// <summary>
/// 处理 WPF 逻辑坐标与屏幕物理像素的转换和原生窗口定位
/// </summary>
internal sealed class WindowPlacement
{
    private const int HudHorizontalOverhangDip = 1;
    private const int SwShowNoActivate = 4;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private readonly Window _window;

    internal WindowPlacement(Window window)
    {
        _window = window;
    }

    internal bool IsMinimized => IsIconic(new WindowInteropHelper(_window).Handle);

    internal static Drawing.Rectangle CalculateHudBounds(Drawing.Rectangle bounds, Size size, Matrix transform)
    {
        int overhang = (int)Math.Round(HudHorizontalOverhangDip * transform.M11);
        int width = Math.Min((int)Math.Round(size.Width * transform.M11), bounds.Width + overhang * 2);
        int height = Math.Min((int)Math.Round(size.Height * transform.M22), bounds.Height);

        return new Drawing.Rectangle(bounds.Left - overhang, bounds.Top, width, height);
    }

    internal Matrix GetWindowTransform()
    {
        // 从托盘首次恢复时窗口尚未显示，先创建句柄以获取实际 DPI。
        nint handle = new WindowInteropHelper(_window).EnsureHandle();

        return HwndSource.FromHwnd(handle)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
    }

    private bool MoveToScreenPoint(int x, int y)
    {
        Matrix transform = GetWindowTransform();
        int width = (int)Math.Round(_window.Width * transform.M11);
        int height = (int)Math.Round(_window.Height * transform.M22);

        return MoveToScreenBounds(x, y, width, height);
    }

    internal bool MoveToScreenBounds(int x, int y, int width, int height)
    {
        nint handle = new WindowInteropHelper(_window).EnsureHandle();
        if (IsIconic(handle) || IsZoomed(handle))
            return false;

        if (GetWindowRect(handle, out NativeRect rect) && rect.Left == x && rect.Top == y &&
            rect.Right - rect.Left == width && rect.Bottom - rect.Top == height)
            return true;

        return SetWindowPos(handle, 0, x, y, width, height, SwpNoZOrder | SwpNoActivate);
    }

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint handle);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint handle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint handle, int command);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint handle, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint handle, nint insertAfter, int x, int y, int width, int height, uint flags);

    internal bool TrySetBestScreenPosition()
    {
        WinForms.Screen? bestScreen = FindBestScreen();
        if (bestScreen == null)
            return false;

        System.Drawing.Rectangle area = bestScreen.WorkingArea;

        return MoveToScreenPoint(area.Left, area.Top);
    }

    private System.Windows.Forms.Screen? FindBestScreen()
    {
        System.Windows.Forms.Screen? bestScreen = null;
        double bestDiff = double.MaxValue;
        Matrix transform = GetWindowTransform();

        foreach (WinForms.Screen screen in DisplayLocator.GetScreens())
        {
            double diff = Math.Abs(screen.Bounds.Width - _window.Width * transform.M11) +
                Math.Abs(screen.Bounds.Height - _window.Height * transform.M22);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestScreen = screen;
            }
        }
        return bestScreen;
    }

    internal void RestoreNormalWindowState()
    {
        // 热插拔后 WPF 可能报告 Normal，但 Windows 仍在显示最小化图标。
        nint handle = new WindowInteropHelper(_window).Handle;
        if (_window.IsVisible && (IsIconic(handle) || IsZoomed(handle)))
            ShowWindow(handle, SwShowNoActivate);

        if (_window.WindowState != WindowState.Normal)
            _window.WindowState = WindowState.Normal;
    }
}