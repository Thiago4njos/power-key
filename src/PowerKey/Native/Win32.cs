using System.Runtime.InteropServices;

namespace PowerKey.Native;

/// <summary>Retângulo em pixels físicos da tela.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct PxRect
{
    public int Left, Top, Right, Bottom;
    public readonly int Width => Right - Left;
    public readonly int Height => Bottom - Top;
    public readonly bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}

internal static class Win32
{
    public const int GWL_EXSTYLE = -20;
    public const long WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
    public const uint SWP_NOACTIVATE = 0x10;
    public static readonly nint HWND_TOPMOST = -1;

    public const int WH_CBT = 5, HCBT_ACTIVATE = 5;
    public delegate nint HookProc(int code, nint w, nint l);
    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")] public static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] public static extern nint CallNextHookEx(nint hook, int code, nint w, nint l);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    public struct MonitorInfo { public int Size; public PxRect Monitor, Work; public uint Flags; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size, Width, Height; public short Planes, BitCount;
        public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant;
    }

    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern nint GetWindowLongPtr(nint h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern nint SetWindowLongPtr(nint h, int i, nint v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(nint h, out PxRect r);
    [DllImport("user32.dll")] private static extern nint MonitorFromRect(ref PxRect r, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(nint m, ref MonitorInfo i);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(nint m, int type, out uint x, out uint y);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    [DllImport("user32.dll")] private static extern nint GetDC(nint h);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint h, nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint o);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint o);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc, ref BitmapInfoHeader bi, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint d, int x, int y, int w, int h, nint s, int sx, int sy, uint rop);

    /// <summary>Área útil e escala (1 = 96 DPI) do monitor onde está o retângulo.</summary>
    public static (PxRect Work, double Scale) MonitorFor(PxRect r)
    {
        nint m = MonitorFromRect(ref r, 2);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(m, ref info);
        return (info.Work, GetDpiForMonitor(m, 0, out uint x, out _) == 0 ? x / 96.0 : 1);
    }

    public static PxRect MonitorBounds(PxRect r)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(MonitorFromRect(ref r, 2), ref info);
        return info.Monitor;
    }

    /// <summary>Copia uma área da tela em BGRA, só na memória. Devolve null se o Windows negar.</summary>
    public static byte[]? CaptureScreen(int x, int y, int w, int h)
    {
        nint screen = GetDC(0), dc = CreateCompatibleDC(screen);
        var bi = new BitmapInfoHeader { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
        nint bmp = CreateDIBSection(screen, ref bi, 0, out nint bits, 0, 0);
        try
        {
            if (bmp == 0) return null;
            nint old = SelectObject(dc, bmp);
            bool ok = BitBlt(dc, 0, 0, w, h, screen, x, y, 0x00CC0020);
            var data = new byte[w * h * 4];
            if (ok) Marshal.Copy(bits, data, 0, data.Length);
            SelectObject(dc, old);
            return ok ? data : null;
        }
        finally
        {
            if (bmp != 0) DeleteObject(bmp);
            DeleteDC(dc);
            ReleaseDC(0, screen);
        }
    }
}
