using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace MagicCenterHub.Services;

/// <summary>
/// 仅拦截进入 HUD 的鼠标移动，保留其他显示器之间的通行。
/// </summary>
internal sealed class HudCursorGuard : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmMouseMove = 0x0200;
    private const int PerMonitorAwareV2 = -4;
    private readonly MouseProc _mouseProc;
    private Dispatcher? _dispatcher;
    private nint _hook;
    private Rectangle _hud;
    private Rectangle[] _allowed = [];

    public HudCursorGuard()
    {
        _mouseProc = OnMouse;
    }

    public void Refresh(WinForms.Screen? screen)
    {
        if (screen is not { Primary: false })
        {
            Stop();
            return;
        }

        _dispatcher ??= StartDispatcher();
        _dispatcher.Invoke(() => ApplyLayout(screen.DeviceName));
    }

    private static Dispatcher StartDispatcher()
    {
        // 独立消息循环避免 UI 卡顿阻塞鼠标，按物理像素匹配不同缩放比例的显示器。
        TaskCompletionSource<Dispatcher> ready = new();
        Thread thread = new(() =>
        {
            SetThreadDpiAwarenessContext(PerMonitorAwareV2);
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        { IsBackground = true, Name = "HUD cursor" };
        thread.Start();

        return ready.Task.GetAwaiter().GetResult();
    }

    private void ApplyLayout(string deviceName)
    {
        List<WinForms.Screen> screens = DisplayLocator.GetScreens();
        WinForms.Screen? hud = screens.FirstOrDefault(screen => !screen.Primary &&
            string.Equals(screen.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
        if (hud == null || screens.Count < 2)
        {
            Unhook();
            return;
        }

        _hud = hud.Bounds;
        _allowed = screens.Where(screen => screen != hud).Select(screen => screen.Bounds).ToArray();
        if (_hook == 0)
            _hook = SetWindowsHookExW(WhMouseLl, _mouseProc, GetModuleHandleW(null), 0);

        if (_hook != 0 && GetPhysicalCursorPos(out Point position) && _hud.Contains(position))
            MoveToEdge(position);
    }

    private nint OnMouse(int code, nint message, nint data)
    {
        if (code == 0 && message == WmMouseMove)
        {
            Point target = Marshal.PtrToStructure<Point>(data); // MSLLHOOKSTRUCT 的首字段是屏幕坐标。
            if (ShouldBlock(target, _hud, _allowed))
            {
                MoveToEdge(target);

                return 1;
            }
        }

        return CallNextHookEx(0, code, message, data);
    }

    private void MoveToEdge(Point target)
    {
        Point edge = NearestPoint(target, _allowed);
        // Windows 可能以不同于安装线程的 DPI 上下文调用鼠标回调。
        nint previous = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        try
        {
            if (!GetPhysicalCursorPos(out Point current) || current != edge)
                SetPhysicalCursorPos(edge.X, edge.Y);
        }
        finally
        {
            SetThreadDpiAwarenessContext(previous);
        }
    }

    internal static bool ShouldBlock(Point target, Rectangle hud, Rectangle[] screens)
    {
        if (screens.Length == 0 || hud.IsEmpty)
            return false;

        foreach (Rectangle screen in screens)
        {
            if (screen.Contains(target))
                return false;
        }

        if (hud.Contains(target))
            return true;

        // Windows 11 的跨屏光标辅助会在钩子放行后把死区坐标跳进 HUD，
        // 在此处拦截朝向 HUD 一侧越界进入死区的移动，避免光标被拉向 HUD 下方。
        Rectangle nearestScreen = FindNearestScreen(target, screens);
        bool blockedTop = hud.Bottom <= nearestScreen.Top && target.Y < nearestScreen.Top;
        bool blockedBottom = hud.Top >= nearestScreen.Bottom && target.Y >= nearestScreen.Bottom;
        bool blockedLeft = hud.Right <= nearestScreen.Left && target.X < nearestScreen.Left;
        bool blockedRight = hud.Left >= nearestScreen.Right && target.X >= nearestScreen.Right;

        return blockedTop || blockedBottom || blockedLeft || blockedRight;
    }

    private static Rectangle FindNearestScreen(Point target, Rectangle[] screens)
    {
        Rectangle nearest = screens[0];
        long bestDistance = long.MaxValue;
        foreach (Rectangle screen in screens)
        {
            int x = Math.Clamp(target.X, screen.Left, screen.Right - 1);
            int y = Math.Clamp(target.Y, screen.Top, screen.Bottom - 1);
            long dx = x - target.X;
            long dy = y - target.Y;
            long distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                nearest = screen;
                bestDistance = distance;
            }
        }

        return nearest;
    }

    internal static Point NearestPoint(Point target, Rectangle[] screens)
    {
        Point nearest = target;
        long bestDistance = long.MaxValue;
        foreach (Rectangle screen in screens)
        {
            int x = Math.Clamp(target.X, screen.Left, screen.Right - 1);
            int y = Math.Clamp(target.Y, screen.Top, screen.Bottom - 1);
            long dx = x - target.X;
            long dy = y - target.Y;
            long distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                nearest = new Point(x, y);
                bestDistance = distance;
            }
        }

        return nearest;
    }

    private void Unhook()
    {
        if (_hook != 0)
            UnhookWindowsHookEx(_hook);

        _hook = 0;
        _hud = Rectangle.Empty;
    }

    private void Stop()
    {
        if (_dispatcher == null)
            return;

        _dispatcher.Invoke(Unhook);
        _dispatcher.InvokeShutdown();
        _dispatcher = null;
    }

    public void Dispose()
    {
        Stop();
    }

    private delegate nint MouseProc(int code, nint message, nint data);

    [DllImport("user32.dll")]
    private static extern nint SetThreadDpiAwarenessContext(nint context);

    [DllImport("user32.dll")]
    private static extern nint SetWindowsHookExW(int idHook, MouseProc callback, nint module, uint threadId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string? moduleName);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll")]
    private static extern bool GetPhysicalCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern bool SetPhysicalCursorPos(int x, int y);
}