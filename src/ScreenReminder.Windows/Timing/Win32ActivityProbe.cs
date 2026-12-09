using ScreenReminder.Core;
using static ScreenReminder.Windows.Platform.NativeMethods;

namespace ScreenReminder.Windows.Timing;

public sealed class Win32ActivityProbe
{
    public ActivitySnapshot Capture()
    {
        var info = new LASTINPUTINFO { Size = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        if (!GetLastInputInfo(ref info))
            return ActivitySnapshot.Unavailable;
        uint now = unchecked((uint)GetTickCount64());
        uint elapsed = unchecked(now - info.Time);
        return new ActivitySnapshot(true, TimeSpan.FromMilliseconds(elapsed));
    }
}
