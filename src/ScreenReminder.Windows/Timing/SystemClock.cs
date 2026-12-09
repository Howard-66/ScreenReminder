using ScreenReminder.Core;

namespace ScreenReminder.Windows.Timing;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public DateTimeOffset LocalNow => DateTimeOffset.Now;
    public TimeSpan Monotonic => TimeSpan.FromMilliseconds(Environment.TickCount64);
}
