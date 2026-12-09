namespace ScreenReminder.Core.Tests;

public sealed class RestAndUnlockTests
{
    [Fact]
    public void NaturalRestCompletion_WaitsForManualEntryWithoutConsumingUnlocks()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();
        var sessionId = engine.RestSessionId;
        ReminderPhaseChangedEventArgs? exitArgs = null;
        engine.PhaseChanged += (_, args) =>
        {
            if (args.CurrentPhase != ReminderPhase.Resting)
                exitArgs = args;
        };

        Assert.False(engine.TryStartWorkAfterRest());
        clock.Advance(TimeSpan.FromMinutes(4));
        engine.Tick(TestData.Active());
        Assert.Equal(TimeSpan.FromMinutes(1), engine.RestRemaining);
        Assert.False(engine.IsRestComplete);
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);
        Assert.Equal(TimeSpan.Zero, engine.RestRemaining);
        Assert.Equal(sessionId, engine.RestSessionId);
        Assert.Equal(0, engine.UsedEarlyUnlocks);
        Assert.Null(exitArgs);

        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
        Assert.Equal(TimeSpan.Zero, engine.RestRemaining);
        Assert.Null(engine.RestEndsAtUtc);
        Assert.Null(engine.RestSessionId);
        Assert.Equal(0, engine.UsedEarlyUnlocks);
        Assert.NotNull(exitArgs);
        Assert.Equal(sessionId, exitArgs.RestSessionId);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void ImmediateRestFromPaused_ManualEntryStartsWork()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);

        Assert.True(engine.StartRestNow());
        Assert.False(engine.StartRestNow());
        Assert.False(engine.ResumeWorkAfterRest);
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
        Assert.Equal(0, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void EarlyUnlock_ConsumesOneUsePerRestAndCreatesNewSessions()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());
        engine.StartRestNow();
        var firstSession = engine.RestSessionId;

        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
        Assert.Equal(1, engine.UsedEarlyUnlocks);
        Assert.Equal(2, engine.RemainingEarlyUnlocks);
        Assert.False(engine.TryEarlyUnlock());
        Assert.Equal(1, engine.UsedEarlyUnlocks);

        engine.StartRestNow();
        Assert.NotEqual(firstSession, engine.RestSessionId);
        Assert.True(engine.TryEarlyUnlock());
        Assert.Equal(2, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void ZeroUnlockQuota_PreventsEarlyUnlockButAllowsCompletedRestEntry()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(
            TestData.Settings(dailyUnlockLimit: 0),
            clock);
        engine.StartRestNow();

        Assert.False(engine.TryEarlyUnlock());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(0, engine.UsedEarlyUnlocks);

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.IsRestComplete);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(0, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void EarlyUnlock_AfterDeadlineDoesNotConsumeQuota()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();
        clock.Advance(TimeSpan.FromMinutes(5));

        Assert.True(engine.IsRestComplete);
        Assert.False(engine.TryEarlyUnlock());
        Assert.Equal(0, engine.UsedEarlyUnlocks);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(0, engine.UsedEarlyUnlocks);
    }

    [Fact]
    public void RestRemaining_UsesUtcAbsoluteDeadline()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.StartRestNow();

        clock.AdvanceUtc(TimeSpan.FromMinutes(2));
        Assert.Equal(TimeSpan.FromMinutes(3), engine.RestRemaining);
        clock.AdvanceUtc(TimeSpan.FromMinutes(3));
        Assert.Equal(TimeSpan.Zero, engine.RestRemaining);
    }
}
