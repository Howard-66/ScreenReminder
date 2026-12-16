namespace ScreenReminder.Core.Tests;

public sealed class SessionLockTests
{
    [Fact]
    public void SessionLock_PausesWorkTimingUntilUnlock()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());
        var atLock = engine.WorkRemaining;

        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromHours(2));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(atLock, engine.WorkRemaining);

        engine.OnSessionUnlock();
        clock.Advance(TimeSpan.FromMinutes(2));
        engine.Tick(TestData.Active());

        Assert.Equal(atLock - TimeSpan.FromMinutes(2), engine.WorkRemaining);
    }

    [Fact]
    public void RepeatedLockAndUnlock_DeductsNothingWhileLocked()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        var atLock = engine.WorkRemaining;

        engine.OnSessionLock();
        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromMinutes(30));
        engine.Tick(TestData.Active());
        engine.OnSessionUnlock();
        engine.OnSessionUnlock();
        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());

        Assert.Equal(atLock - TimeSpan.FromSeconds(30), engine.WorkRemaining);
    }

    [Fact]
    public void SessionLock_DoesNotPauseRestOrConsumeUnlocks()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();
        var deadline = engine.RestEndsAtUtc;

        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromMinutes(2));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(deadline, engine.RestEndsAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(3), engine.RestRemaining);
        Assert.Equal(0, engine.UsedEarlyUnlocks);

        engine.OnSessionUnlock();

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(3, engine.RemainingEarlyUnlocks);
    }

    [Fact]
    public void RestExpiringWhileLocked_WaitsForManualEntryAfterUnlock()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();

        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromMinutes(10));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);

        engine.OnSessionUnlock();

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
    }

    [Fact]
    public void ResumeWhileStillLocked_KeepsWorkPaused()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());
        var atLock = engine.WorkRemaining;

        engine.OnSessionLock();
        engine.OnSystemSuspend();
        clock.Advance(TimeSpan.FromHours(8));
        engine.OnSystemResume();
        clock.Advance(TimeSpan.FromMinutes(30));
        engine.Tick(TestData.Active());

        Assert.Equal(atLock, engine.WorkRemaining);

        engine.OnSessionUnlock();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());

        Assert.Equal(atLock - TimeSpan.FromMinutes(1), engine.WorkRemaining);
    }

    [Fact]
    public void AutoStartedWorkWhileLocked_StaysFrozenUntilUnlock()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromMinutes(10));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        var atAutoStart = engine.WorkRemaining;

        clock.Advance(TimeSpan.FromMinutes(30));
        engine.Tick(TestData.Active());

        Assert.Equal(atAutoStart, engine.WorkRemaining);

        engine.OnSessionUnlock();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());

        Assert.Equal(atAutoStart - TimeSpan.FromMinutes(1), engine.WorkRemaining);
    }

    [Fact]
    public void SessionLock_KeepsDynamicTimingWaiting()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(
            TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));
        Assert.True(engine.IsWaitingForActivity);

        engine.OnSessionLock();
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active());

        Assert.True(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        engine.OnSessionUnlock();
        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());

        Assert.False(engine.IsWaitingForActivity);
    }
}
