using System.Windows;
using System.Windows.Interop;
using static ScreenReminder.Windows.Platform.NativeMethods;

namespace ScreenReminder.Windows.Platform;

internal sealed record DisplayInfo(string DeviceName, IntPtr Handle, RECT Bounds, RECT WorkArea, bool IsPrimary, uint DpiX, uint DpiY)
{
    public double ScaleX => DpiX / 96d;
    public double ScaleY => DpiY / 96d;
}

internal static class DisplayManager
{
    public static IReadOnlyList<DisplayInfo> GetDisplays()
    {
        var displays = new List<DisplayInfo>();
        bool enumerated = EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data) =>
        {
            var info = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>(), Device = string.Empty };
            if (GetMonitorInfo(monitor, ref info))
            {
                if (GetDpiForMonitor(monitor, 0, out uint dpiX, out uint dpiY) != 0)
                {
                    dpiX = 96;
                    dpiY = 96;
                }
                if (dpiX == 0) dpiX = 96;
                if (dpiY == 0) dpiY = 96;
                displays.Add(new DisplayInfo(info.Device, monitor, info.Monitor, info.WorkArea, (info.Flags & 1) != 0, dpiX, dpiY));
            }
            return true;
        }, IntPtr.Zero);
        return enumerated ? displays : Array.Empty<DisplayInfo>();
    }

    public static bool SetPixelBounds(Window window, RECT bounds, bool topmost = true)
    {
        var handle = new WindowInteropHelper(window).Handle;
        return handle != IntPtr.Zero && SetWindowPos(handle, topmost ? HWND_TOPMOST : IntPtr.Zero,
            bounds.Left, bounds.Top, bounds.Width, bounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    public static bool TryGetPixelBounds(Window window, out RECT bounds)
    {
        bounds = default;
        var handle = new WindowInteropHelper(window).Handle;
        return handle != IntPtr.Zero && GetWindowRect(handle, out bounds);
    }
}
