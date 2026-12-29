using System.Text.Json.Serialization;

namespace ScreenReminder.Core;

public enum ReminderPhase
{
    WorkRunning,
    WorkPaused,
    Resting
}

public enum RestLockMode
{
    Standard,
    Enhanced
}

public enum UiLanguage
{
    SimplifiedChinese,
    English
}

public sealed record ReminderSettings
{
    public long WorkDurationTicks { get; init; } = TimeSpan.FromMinutes(25).Ticks;

    public long RestDurationTicks { get; init; } = TimeSpan.FromMinutes(3).Ticks;

    public bool DynamicTimingEnabled { get; init; }

    public bool AutoStartWorkAfterRest { get; init; }

    public double FloatingWindowOpacity { get; init; } = 0.78;

    public int DailyEarlyUnlockLimit { get; init; } = 3;

    public RestLockMode RestLockMode { get; init; } = RestLockMode.Standard;

    public UiLanguage UiLanguage { get; init; } = UiLanguage.SimplifiedChinese;

    public bool LaunchAtStartup { get; init; }

    [JsonIgnore]
    public TimeSpan WorkDuration => TimeSpan.FromTicks(WorkDurationTicks);

    [JsonIgnore]
    public TimeSpan RestDuration => TimeSpan.FromTicks(RestDurationTicks);

    public void Validate()
    {
        if (WorkDurationTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(WorkDurationTicks),
                "Work duration must be positive.");
        }

        if (RestDurationTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(RestDurationTicks),
                "Rest duration must be positive.");
        }

        if (double.IsNaN(FloatingWindowOpacity) || FloatingWindowOpacity < 0.2 || FloatingWindowOpacity > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(FloatingWindowOpacity),
                "Floating window opacity must be between 20% and 100%.");
        }

        if (DailyEarlyUnlockLimit < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(DailyEarlyUnlockLimit),
                "Daily early unlock limit cannot be negative.");
        }

        if (!Enum.IsDefined(RestLockMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(RestLockMode),
                "The rest lock mode is invalid.");
        }

        if (!Enum.IsDefined(UiLanguage))
        {
            throw new ArgumentOutOfRangeException(
                nameof(UiLanguage),
                "The interface language is invalid.");
        }
    }

    public ReminderSettings DeepCopy() => new()
    {
        WorkDurationTicks = WorkDurationTicks,
        RestDurationTicks = RestDurationTicks,
        DynamicTimingEnabled = DynamicTimingEnabled,
        AutoStartWorkAfterRest = AutoStartWorkAfterRest,
        FloatingWindowOpacity = FloatingWindowOpacity,
        DailyEarlyUnlockLimit = DailyEarlyUnlockLimit,
        RestLockMode = RestLockMode,
        UiLanguage = UiLanguage,
        LaunchAtStartup = LaunchAtStartup
    };
}

public sealed class PersistentState
{
    public ReminderPhase Phase { get; set; } = ReminderPhase.WorkPaused;

    public long WorkRemainingTicks { get; set; } = TimeSpan.FromMinutes(25).Ticks;

    public bool IsWaitingForActivity { get; set; }

    public DateTimeOffset? RestEndsAtUtc { get; set; }

    public bool ResumeWorkAfterRest { get; set; } = true;

    public RestLockMode ActiveRestLockMode { get; set; } = RestLockMode.Standard;

    public Guid? RestSessionId { get; set; }

    public DateOnly LocalUnlockDate { get; set; }

    public int UsedEarlyUnlocks { get; set; }

    public string? OverlayMonitorDeviceName { get; set; }

    public int OverlayOffsetX { get; set; }

    public int OverlayOffsetY { get; set; }

    public string? OverlayMonitorBounds { get; set; }

    public DateTimeOffset? LastBootUtc { get; set; }

    public DateTimeOffset? LastCheckpointUtc { get; set; }

    public PersistentState DeepCopy() => new()
    {
        Phase = Phase,
        WorkRemainingTicks = WorkRemainingTicks,
        IsWaitingForActivity = IsWaitingForActivity,
        RestEndsAtUtc = RestEndsAtUtc,
        ResumeWorkAfterRest = ResumeWorkAfterRest,
        ActiveRestLockMode = ActiveRestLockMode,
        RestSessionId = RestSessionId,
        LocalUnlockDate = LocalUnlockDate,
        UsedEarlyUnlocks = UsedEarlyUnlocks,
        OverlayMonitorDeviceName = OverlayMonitorDeviceName,
        OverlayOffsetX = OverlayOffsetX,
        OverlayOffsetY = OverlayOffsetY,
        OverlayMonitorBounds = OverlayMonitorBounds,
        LastBootUtc = LastBootUtc,
        LastCheckpointUtc = LastCheckpointUtc
    };
}
