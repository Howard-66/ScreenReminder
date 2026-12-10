namespace ScreenReminder.Core.Tests;

internal static class TestData
{
    public static ReminderSettings Settings(
        long? workTicks = null,
        long? restTicks = null,
        bool dynamicTiming = false,
        bool autoStartWorkAfterRest = false,
        int dailyUnlockLimit = 3,
        RestLockMode lockMode = RestLockMode.Standard,
        UiLanguage language = UiLanguage.SimplifiedChinese) => new()
    {
        WorkDurationTicks = workTicks ?? TimeSpan.FromMinutes(10).Ticks,
        RestDurationTicks = restTicks ?? TimeSpan.FromMinutes(5).Ticks,
        DynamicTimingEnabled = dynamicTiming,
        AutoStartWorkAfterRest = autoStartWorkAfterRest,
        DailyEarlyUnlockLimit = dailyUnlockLimit,
        RestLockMode = lockMode,
        UiLanguage = language
    };

    public static ActivitySnapshot Active(TimeSpan? timeSinceLastInput = null) =>
        ActivitySnapshot.Available(timeSinceLastInput ?? TimeSpan.Zero);
}
