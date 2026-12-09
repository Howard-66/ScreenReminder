using System.Diagnostics;

namespace ScreenReminder.Core;

public interface IClock
{
    DateTimeOffset UtcNow { get; }

    DateTimeOffset LocalNow { get; }

    TimeSpan Monotonic { get; }
}

public sealed class SystemClock : IClock
{
    public static SystemClock Instance { get; } = new();

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTimeOffset LocalNow => DateTimeOffset.Now;

    public TimeSpan Monotonic => Stopwatch.GetElapsedTime(0, Stopwatch.GetTimestamp());
}
