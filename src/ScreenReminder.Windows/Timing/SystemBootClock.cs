namespace ScreenReminder.Windows.Timing;

internal static class SystemBootClock
{
    public static DateTimeOffset CurrentBootUtc =>
        DateTimeOffset.UtcNow - TimeSpan.FromMilliseconds(Environment.TickCount64);
}
