namespace ScreenReminder.Core.Tests;

public sealed class PersistenceAndSleepTests
{
    [Theory]
    [InlineData(ReminderPhase.WorkRunning)]
    [InlineData(ReminderPhase.WorkPaused)]
    public void Restart_RestoresSavedWorkWithoutDeductingOfflineTime(ReminderPhase phase)
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = phase,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            LastCheckpointUtc = clock.UtcNow - TimeSpan.FromHours(8)
        };
        clock.Advance(TimeSpan.FromHours(8));

        var engine = new ReminderEngine(TestData.Settings(), clock, saved);
        Assert.Equal(TimeSpan.FromMinutes(4), engine.WorkRemaining);
        Assert.Equal(phase, engine.Phase);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());
        Assert.Equal(
            TimeSpan.FromMinutes(4) - (phase == ReminderPhase.WorkRunning
                ? TimeSpan.FromSeconds(1)
                : TimeSpan.Zero),
            engine.WorkRemaining);
    }

    [Fact]
    public void Restart_UnexpiredRestKeepsDeadlineSessionAndLockMode()
    {
        var clock = new FakeClock();
        var sessionId = Guid.NewGuid();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.Resting,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            RestEndsAtUtc = clock.UtcNow + TimeSpan.FromMinutes(3),
            ResumeWorkAfterRest = false,
            ActiveRestLockMode = RestLockMode.Enhanced,
            RestSessionId = sessionId
        };

        var engine = new ReminderEngine(TestData.Settings(), clock, saved);
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(3), engine.RestRemaining);
        Assert.Equal(sessionId, engine.RestSessionId);
        Assert.Equal(RestLockMode.Enhanced, engine.ActiveRestLockMode);

        clock.Advance(TimeSpan.FromMinutes(3));
        engine.Tick(TestData.Active());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);
        Assert.Equal(sessionId, engine.RestSessionId);

        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
    }

    [Fact]
    public void Restart_ExpiredRestWaitsForManualEntryByDefault()
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.Resting,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            RestEndsAtUtc = clock.UtcNow - TimeSpan.FromSeconds(1),
            ResumeWorkAfterRest = true,
            RestSessionId = Guid.NewGuid()
        };

        var engine = new ReminderEngine(TestData.Settings(), clock, saved);

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);
        Assert.Equal(TimeSpan.Zero, engine.RestRemaining);
        Assert.Equal(saved.RestEndsAtUtc, engine.RestEndsAtUtc);
        Assert.Equal(saved.RestSessionId, engine.RestSessionId);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
    }

    [Fact]
    public void Restart_ExpiredRestCompletesImmediatelyWhenAutoStartIsEnabled()
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.Resting,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            RestEndsAtUtc = clock.UtcNow - TimeSpan.FromSeconds(1),
            ResumeWorkAfterRest = true,
            RestSessionId = Guid.NewGuid()
        };

        var engine = new ReminderEngine(
            TestData.Settings(autoStartWorkAfterRest: true), clock, saved);

        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
        Assert.Null(engine.RestEndsAtUtc);
        Assert.Null(engine.RestSessionId);
    }

    [Fact]
    public void SystemSleep_IsNotDeductedFromWork()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(TestData.Active());
        var beforeSleep = engine.WorkRemaining;

        engine.OnSystemSuspend();
        clock.Advance(TimeSpan.FromHours(8));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(beforeSleep, engine.WorkRemaining);

        engine.OnSystemResume();
        Assert.Equal(beforeSleep, engine.WorkRemaining);
        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());
        Assert.Equal(beforeSleep - TimeSpan.FromSeconds(1), engine.WorkRemaining);
    }

    [Fact]
    public void SystemResume_KeepsExpiredRestWaitingForManualEntryByDefault()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();

        engine.OnSystemSuspend();
        clock.Advance(TimeSpan.FromHours(1));
        engine.OnSystemResume();

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);
        Assert.NotNull(engine.RestEndsAtUtc);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
    }

    [Fact]
    public void SystemResume_CompletesExpiredRestWhenAutoStartIsEnabled()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(
            TestData.Settings(autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        engine.OnSystemSuspend();
        clock.Advance(TimeSpan.FromHours(1));
        engine.OnSystemResume();

        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
        Assert.Null(engine.RestEndsAtUtc);
    }

    [Fact]
    public void ExportedState_IsDeepCopyAndConstructorCopiesInput()
    {
        var clock = new FakeClock();
        var sessionId = Guid.NewGuid();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.Resting,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            RestEndsAtUtc = clock.UtcNow + TimeSpan.FromMinutes(3),
            RestSessionId = sessionId,
            ResumeWorkAfterRest = false,
            OverlayMonitorDeviceName = "DISPLAY2",
            OverlayOffsetX = -200,
            OverlayOffsetY = 100
        };
        var engine = new ReminderEngine(TestData.Settings(), clock, saved);
        saved.WorkRemainingTicks = 1;
        saved.OverlayOffsetX = 9999;
        Assert.Equal(TimeSpan.FromMinutes(4), engine.WorkRemaining);

        var exported = engine.ExportState();
        exported.WorkRemainingTicks = 0;
        exported.RestEndsAtUtc = null;
        exported.RestSessionId = Guid.NewGuid();
        exported.OverlayMonitorDeviceName = "OTHER";
        exported.OverlayOffsetX = 500;
        exported.UsedEarlyUnlocks = 99;

        var current = engine.State;
        Assert.Equal(TimeSpan.FromMinutes(4).Ticks, current.WorkRemainingTicks);
        Assert.Equal(clock.UtcNow + TimeSpan.FromMinutes(3), current.RestEndsAtUtc);
        Assert.Equal(sessionId, current.RestSessionId);
        Assert.Equal("DISPLAY2", current.OverlayMonitorDeviceName);
        Assert.Equal(-200, current.OverlayOffsetX);
        Assert.Equal(0, current.UsedEarlyUnlocks);
        Assert.NotSame(exported, current);
        Assert.NotSame(engine.Settings, engine.Settings);
    }
}
