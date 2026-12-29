namespace ScreenReminder.Core;

public static class SystemRestartPolicy
{
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static bool IsSystemRestart(DateTimeOffset? lastBootUtc, DateTimeOffset currentBootUtc) =>
        lastBootUtc is { } previous && (currentBootUtc - previous).Duration() > Tolerance;
}
