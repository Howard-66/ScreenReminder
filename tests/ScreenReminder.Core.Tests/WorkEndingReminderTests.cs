namespace ScreenReminder.Core.Tests;

public sealed class WorkEndingReminderTests
{
    [Fact]
    public void WorkEndingSoon_RaisedOnceWhenRemainingDropsToOneMinute()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(9) - TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());
        Assert.Equal(0, raised);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);
        Assert.True(engine.WorkRemaining < TimeSpan.FromMinutes(1));

        clock.Advance(TimeSpan.FromSeconds(20));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);
    }

    [Fact]
    public void WorkEndingSoon_NotRaisedWhenWorkExpiresWithoutCrossingTheLeadTime()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(10));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void WorkEndingSoon_RearmedAfterDelay()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);

        Assert.True(engine.Delay(TimeSpan.FromMinutes(15)));
        clock.Advance(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(29));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);

        clock.Advance(TimeSpan.FromSeconds(2));
        engine.Tick(TestData.Active());
        Assert.Equal(2, raised);
    }

    [Fact]
    public void WorkEndingSoon_RearmedAfterResetWork()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);

        Assert.True(engine.ResetWork());
        clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(2, raised);
    }

    [Fact]
    public void WorkEndingSoon_RearmedInTheNextWorkCycle()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(1, raised);

        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);

        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active());
        Assert.True(engine.TryStartWorkAfterRest());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);

        clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());
        Assert.Equal(2, raised);
    }

    [Fact]
    public void WorkEndingSoon_NotRaisedWhilePausedOrWaitingForActivity()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(
            TestData.Settings(dynamicTiming: true, autoStartWorkAfterRest: true), clock);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;
        engine.Start();
        engine.StartRestNow();
        clock.Advance(TimeSpan.FromMinutes(5));
        engine.Tick(TestData.Active(TimeSpan.FromMinutes(5)));

        Assert.True(engine.IsWaitingForActivity);
        clock.Advance(TimeSpan.FromMinutes(30));
        engine.Tick(TestData.Active());
        Assert.Equal(0, raised);

        engine.Pause();
        clock.Advance(TimeSpan.FromMinutes(30));
        engine.Tick(TestData.Active());
        Assert.Equal(0, raised);
    }

    [Fact]
    public void WorkEndingSoon_RaisedAfterRestoringStateInsideTheLeadTime()
    {
        var clock = new FakeClock();
        var saved = new PersistentState
        {
            Phase = ReminderPhase.WorkRunning,
            WorkRemainingTicks = TimeSpan.FromSeconds(40).Ticks
        };
        var engine = new ReminderEngine(TestData.Settings(), clock, saved);
        int raised = 0;
        engine.WorkEndingSoon += (_, _) => raised++;

        clock.Advance(TimeSpan.FromSeconds(1));
        engine.Tick(TestData.Active());

        Assert.Equal(1, raised);
    }
}
