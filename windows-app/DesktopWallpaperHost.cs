using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace NeonWallpaper;

/// <summary>
/// Places the wallpaper window in the Windows desktop layer behind desktop icons.
/// The WorkerW technique uses undocumented Explorer shell behavior, so a fallback
/// to Progman is included for newer Windows 11 desktop compositions.
/// </summary>
internal static class DesktopWallpaperHost
{
    private const uint WorkerWMessage = 0x052C;
    private const uint SendMessageTimeoutFlags = 0x0002; // SMTO_ABORTIFHUNG
    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;

    private const long WsChild = 0x40000000L;
    private const long WsPopup = unchecked((int)0x80000000);
    private const long WsVisible = 0x10000000L;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExAppWindow = 0x00040000L;
    private const long WsExNoActivate = 0x08000000L;

    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const uint SwpFrameChanged = 0x0020;

    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    public static void Attach(IntPtr wallpaperHwnd)
    {
        if (wallpaperHwnd == IntPtr.Zero)
            throw new ArgumentException("Дескриптор окна обоев не создан.", nameof(wallpaperHwnd));

        var progman = FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось найти окно рабочего стола Windows.");

        // Ask Explorer to create the WorkerW layer used by live wallpaper applications.
        _ = SendMessageTimeout(progman, WorkerWMessage, new IntPtr(0xD), new IntPtr(1),
            SendMessageTimeoutFlags, 1000, out _);

        IntPtr worker = IntPtr.Zero;
        IntPtr shellView = IntPtr.Zero;

        // Explorer can create the WorkerW asynchronously after receiving the shell message.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            worker = FindWallpaperWorker(out shellView);
            if (worker != IntPtr.Zero)
                break;

            Thread.Sleep(100);
        }

        var usingProgmanFallback = worker == IntPtr.Zero;
        if (usingProgmanFallback)
            worker = progman;

        var style = GetWindowLongPtr(wallpaperHwnd, GwlStyle).ToInt64();
        style = (style & ~WsPopup) | WsChild | WsVisible;
        _ = SetWindowLongPtr(wallpaperHwnd, GwlStyle, new IntPtr(style));

        var exStyle = GetWindowLongPtr(wallpaperHwnd, GwlExStyle).ToInt64();
        exStyle = (exStyle | WsExToolWindow | WsExNoActivate) & ~WsExAppWindow;
        _ = SetWindowLongPtr(wallpaperHwnd, GwlExStyle, new IntPtr(exStyle));

        Marshal.SetLastPInvokeError(0);
        _ = SetParent(wallpaperHwnd, worker);
        int parentError = Marshal.GetLastWin32Error();
        if (parentError != 0)
            throw new Win32Exception(parentError, "Не удалось связать окно обоев с рабочим столом Windows.");

        var width = Math.Max(1, GetSystemMetrics(SmCxVirtualScreen));
        var height = Math.Max(1, GetSystemMetrics(SmCyVirtualScreen));

        // In the Progman fallback, place the wallpaper immediately behind the icon view.
        var insertAfter = usingProgmanFallback && shellView != IntPtr.Zero
            ? shellView
            : IntPtr.Zero;

        if (!SetWindowPos(wallpaperHwnd, insertAfter, 0, 0, width, height,
                SwpNoActivate | SwpShowWindow | SwpFrameChanged))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось разместить окно обоев на рабочем столе.");
        }
    }

    private static IntPtr FindWallpaperWorker(out IntPtr shellView)
    {
        IntPtr worker = IntPtr.Zero;
        IntPtr foundShellView = IntPtr.Zero;

        EnumWindowsProc callback = (topLevel, _) =>
        {
            var view = FindWindowEx(topLevel, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (view == IntPtr.Zero)
                return true;

            foundShellView = view;
            worker = FindWindowEx(IntPtr.Zero, topLevel, "WorkerW", null);
            return false;
        };

        _ = EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        shellView = foundShellView;
        return worker;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y,
        int width, int height, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr wParam,
        IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
}
