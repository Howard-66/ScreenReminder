namespace ScreenReminder.Core.Tests;

public sealed class SystemRestartTests
{
    [Theory]
    [InlineData(ReminderPhase.WorkRunning)]
    [InlineData(ReminderPhase.WorkPaused)]
    public void RestartWorkCycle_StartsAFullWorkCycleFromTheSavedState(ReminderPhase phase)
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = phase,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks
        };
        var engine = new ReminderEngine(TestData.Settings(), clock, saved);

        Assert.True(engine.RestartWorkCycle());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(30), engine.WorkRemaining);
    }

    [Fact]
    public void RestartWorkCycle_UsesTheLatestConfiguredDuration()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.UpdateSettings(TestData.Settings(workTicks: TimeSpan.FromMinutes(20).Ticks));

        Assert.True(engine.RestartWorkCycle());
        Assert.Equal(TimeSpan.FromMinutes(20), engine.WorkRemaining);
    }

    [Fact]
    public void RestartWorkCycle_StartsCountingWithoutWaitingForActivity()
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.WorkRunning,
            WorkRemainingTicks = TimeSpan.FromMinutes(4).Ticks,
            IsWaitingForActivity = true
        };
        var engine = new ReminderEngine(
            TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock, saved);
        Assert.True(engine.IsWaitingForActivity);

        Assert.True(engine.RestartWorkCycle());

        Assert.False(engine.IsWaitingForActivity);
        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(1)));
        Assert.Equal(TimeSpan.FromMinutes(9), engine.WorkRemaining);
    }

    [Fact]
    public void RestartWorkCycle_IsRejectedDuringRest()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        engine.StartRestNow();
        var deadline = engine.RestEndsAtUtc;

        Assert.False(engine.RestartWorkCycle());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(deadline, engine.RestEndsAtUtc);
    }

    [Fact]
    public void SystemRestartPolicy_DetectsABootTimeChange()
    {
        var boot = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

        Assert.False(SystemRestartPolicy.IsSystemRestart(null, boot));
        Assert.False(SystemRestartPolicy.IsSystemRestart(boot, boot));
        Assert.False(SystemRestartPolicy.IsSystemRestart(boot, boot + TimeSpan.FromMinutes(2)));
        Assert.True(SystemRestartPolicy.IsSystemRestart(boot, boot + TimeSpan.FromHours(3)));
        Assert.True(SystemRestartPolicy.IsSystemRestart(boot, boot - TimeSpan.FromHours(3)));
    }
}
