namespace ScreenReminder.Core.Tests;

public sealed class DynamicActivityTests
{
    [Fact]
    public void NaturalRestCompletion_WaitsForNewActivityThenRunsContinuously()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.True(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(TestData.Active(TimeSpan.FromSeconds(10)));
        Assert.True(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active(TimeSpan.FromSeconds(1)));
        Assert.False(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(20));
        engine.Tick(TestData.Active(TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(21), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(5));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(26), engine.WorkRemaining);
        Assert.False(engine.ActivityDetectionFailed);
    }

    [Fact]
    public void DynamicTimingDisabled_StartsImmediatelyAfterAutomaticRestCompletion()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(
            TestData.Settings(dynamicTiming: false, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.False(engine.IsWaitingForActivity);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void ManualEntryAfterRest_StartsImmediatelyEvenWhenDynamicTimingEnabled()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true), clock);
        engine.Start();
        engine.StartRestNow();

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.False(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void EarlyUnlock_CountsAsActivityAndStartsImmediately()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();

        Assert.True(engine.TryEarlyUnlock());
        Assert.False(engine.IsWaitingForActivity);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void ExplicitStart_CountsAsActivity()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);

        engine.Start();
        Assert.False(engine.IsWaitingForActivity);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), engine.WorkRemaining);
    }

    [Fact]
    public void DetectionFailure_OnlyMattersWhileWaitingForActivity()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(ActivitySnapshot.Unavailable);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.True(engine.IsWaitingForActivity);
        Assert.True(engine.ActivityDetectionFailed);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(TestData.Active(TimeSpan.FromSeconds(1)));
        Assert.False(engine.IsWaitingForActivity);
        Assert.False(engine.ActivityDetectionFailed);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.False(engine.ActivityDetectionFailed);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void Restart_PreservesWaitingAndStartedStates()
    {
        var clock = new FakeClock();
        var settings = TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true);
        var engine = new ReminderEngine(settings, clock);
        engine.Start();
        engine.StartRestNow();
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));
        Assert.True(engine.IsWaitingForActivity);

        var restoredWaiting = new ReminderEngine(settings, clock, engine.ExportState());
        Assert.True(restoredWaiting.IsWaitingForActivity);
        clock.Advance(TimeSpan.FromSeconds(2));
        restoredWaiting.Tick(TestData.Active(TimeSpan.FromSeconds(10)));
        Assert.Equal(TimeSpan.FromMinutes(10), restoredWaiting.WorkRemaining);

        restoredWaiting.Tick(TestData.Active());
        Assert.False(restoredWaiting.IsWaitingForActivity);
        var restoredStarted = new ReminderEngine(settings, clock, restoredWaiting.ExportState());
        Assert.False(restoredStarted.IsWaitingForActivity);

        clock.Advance(TimeSpan.FromSeconds(2));
        restoredStarted.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), restoredStarted.WorkRemaining);
    }

    [Fact]
    public void ResetWork_PreservesDynamicWaitingAndStartedStates()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        engine.Start();
        engine.StartRestNow();
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));

        Assert.True(engine.ResetWork());
        Assert.True(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());
        clock.Advance(TimeSpan.FromSeconds(3));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.True(engine.ResetWork());
        Assert.False(engine.IsWaitingForActivity);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }
}
