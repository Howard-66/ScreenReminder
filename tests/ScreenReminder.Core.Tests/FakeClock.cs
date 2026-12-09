namespace ScreenReminder.Core.Tests;

public sealed class FakeClock : IClock
{
    public FakeClock(
        DateTimeOffset? utcNow = null,
        DateTimeOffset? localNow = null,
        TimeSpan? monotonic = null)
    {
        UtcNow = utcNow ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        LocalNow = localNow ?? UtcNow;
        Monotonic = monotonic ?? TimeSpan.Zero;
    }

    public DateTimeOffset UtcNow { get; private set; }

    public DateTimeOffset LocalNow { get; private set; }

    public TimeSpan Monotonic { get; private set; }

    public void Advance(TimeSpan delta)
    {
        UtcNow += delta;
        LocalNow += delta;
        Monotonic += delta;
    }

    public void AdvanceMonotonic(TimeSpan delta) => Monotonic += delta;

    public void AdvanceUtc(TimeSpan delta) => UtcNow += delta;
}
