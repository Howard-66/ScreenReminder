namespace ScreenReminder.Core.Tests;

public sealed class SettingsAndUnlockPolicyTests
{
    [Fact]
    public void UpdateSettings_DurationsApplyNextCycleAndCurrentRestIsUnchanged()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());

        engine.UpdateSettings(TestData.Settings(
            workTicks: TimeSpan.FromMinutes(20).Ticks,
            restTicks: TimeSpan.FromMinutes(8).Ticks,
            lockMode: RestLockMode.Enhanced));
        Assert.Equal(TimeSpan.FromMinutes(9), engine.WorkRemaining);

        engine.StartRestNow();
        var currentDeadline = engine.RestEndsAtUtc;
        Assert.Equal(clock.UtcNow + TimeSpan.FromMinutes(8), currentDeadline);
        Assert.Equal(RestLockMode.Enhanced, engine.ActiveRestLockMode);

        engine.UpdateSettings(TestData.Settings(
            workTicks: TimeSpan.FromMinutes(30).Ticks,
            restTicks: TimeSpan.FromMinutes(12).Ticks,
            lockMode: RestLockMode.Standard));
        Assert.Equal(currentDeadline, engine.RestEndsAtUtc);
        Assert.Equal(RestLockMode.Enhanced, engine.ActiveRestLockMode);

        clock.Advance(TimeSpan.FromMinutes(8));
        engine.Tick(TestData.Active());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(TimeSpan.FromMinutes(30), engine.WorkRemaining);
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
    }

    [Fact]
    public void UpdateSettings_DynamicTimingAppliesImmediately()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: false), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);

        engine.UpdateSettings(TestData.Settings(dynamicTiming: true));
        Assert.True(engine.IsWaitingForActivity);
        clock.Advance(TimeSpan.FromSeconds(5));
        engine.Tick(TestData.Active(TimeSpan.FromSeconds(6)));
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
        Assert.True(engine.IsWaitingForActivity);

        engine.UpdateSettings(TestData.Settings(dynamicTiming: false));
        Assert.False(engine.IsWaitingForActivity);
        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(3), engine.WorkRemaining);
    }

    [Fact]
    public void UpdateSettings_QuotaIsImmediateAndUsedCountIsRetained()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.StartRestNow();
        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(1, engine.UsedEarlyUnlocks);

        engine.UpdateSettings(TestData.Settings(dailyUnlockLimit: 1));
        Assert.Equal(1, engine.UsedEarlyUnlocks);
        Assert.Equal(0, engine.RemainingEarlyUnlocks);
        engine.StartRestNow();
        Assert.False(engine.TryEarlyUnlock());

        engine.UpdateSettings(TestData.Settings(dailyUnlockLimit: 2));
        Assert.Equal(1, engine.UsedEarlyUnlocks);
        Assert.Equal(1, engine.RemainingEarlyUnlocks);
        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(2, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void UpdateSettings_AppliesInterfaceLanguage()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);

        engine.UpdateSettings(TestData.Settings(language: UiLanguage.English));

        Assert.Equal(UiLanguage.English, engine.Settings.UiLanguage);
    }

    [Fact]
    public void LocalDateChange_ResetsUsedUnlocks()
    {
        var localStart = new DateTimeOffset(2026, 1, 1, 23, 59, 0, TimeSpan.Zero);
        var clock = new FakeClock(localStart, localStart);
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.StartRestNow();
        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(1, engine.UsedEarlyUnlocks);

        clock.Advance(TimeSpan.FromMinutes(2));
        engine.Tick(TestData.Active());

        Assert.Equal(new DateOnly(2026, 1, 2), engine.LocalUnlockDate);
        Assert.Equal(0, engine.UsedEarlyUnlocks);
        engine.StartRestNow();
        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(1, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void Tick_RaisesStateChangedAsUiHeartbeat()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        var notifications = 0;
        engine.StateChanged += (_, _) => notifications++;

        engine.Tick(TestData.Active());
        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());

        Assert.Equal(2, notifications);
    }
}
