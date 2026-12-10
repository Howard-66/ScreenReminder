namespace ScreenReminder.Core.Tests;

public sealed class WorkTimerTests
{
    [Fact]
    public void StartPauseResume_UsesElapsedMonotonicTimeWithoutDoubleDeduction()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);

        engine.Start();
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());

        Assert.Equal(TimeSpan.FromMinutes(9.5), engine.WorkRemaining);

        engine.Pause();
        engine.Pause();
        clock.Advance(TimeSpan.FromMinutes(2));
        engine.Tick(TestData.Active());
        Assert.Equal(TimeSpan.FromMinutes(9.5), engine.WorkRemaining);

        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(15));
        engine.Tick(TestData.Active());
        engine.Tick(TestData.Active());

        Assert.Equal(TimeSpan.FromMinutes(9.25), engine.WorkRemaining);
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
    }

    [Fact]
    public void WorkTimer_DoesNotUseTickCountOrWallClockChanges()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();

        engine.Tick(ActivitySnapshot.Unavailable);
        engine.Tick(ActivitySnapshot.Unavailable);
        clock.AdvanceUtc(TimeSpan.FromHours(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.AdvanceMonotonic(TimeSpan.FromSeconds(2));
        engine.Tick(ActivitySnapshot.Unavailable);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(2), engine.WorkRemaining);
    }

    [Fact]
    public void WorkExpiry_EntersRestAtAbsoluteUtcDeadline()
    {
        var clock = new FakeClock();
        var settings = TestData.Settings(
            workTicks: TimeSpan.FromMinutes(1).Ticks,
            restTicks: TimeSpan.FromMinutes(5).Ticks,
            lockMode: RestLockMode.Enhanced);
        var engine = new ReminderEngine(settings, clock);
        ReminderPhaseChangedEventArgs? phaseChange = null;
        engine.PhaseChanged += (_, args) => phaseChange = args;
        engine.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        engine.Tick(TestData.Active());

        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(TimeSpan.Zero, engine.WorkRemaining);
        Assert.Equal(clock.UtcNow + TimeSpan.FromMinutes(5), engine.RestEndsAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(5), engine.RestRemaining);
        Assert.NotNull(engine.RestSessionId);
        Assert.Equal(RestLockMode.Enhanced, engine.ActiveRestLockMode);
        Assert.True(engine.ResumeWorkAfterRest);
        Assert.NotNull(phaseChange);
        Assert.Equal(ReminderPhase.WorkRunning, phaseChange.PreviousPhase);
        Assert.Equal(ReminderPhase.Resting, phaseChange.CurrentPhase);
        Assert.Equal(engine.RestSessionId, phaseChange.RestSessionId);
    }

    [Fact]
    public void Delay_AccumulatesAndRejectsInvalidValuesAndOverflow()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(10));

        Assert.True(engine.Delay(TimeSpan.FromMinutes(1)));
        Assert.Equal(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(50), engine.WorkRemaining);
        Assert.True(engine.Delay(TimeSpan.FromSeconds(30)));
        Assert.False(engine.Delay(TimeSpan.Zero));
        Assert.False(engine.Delay(TimeSpan.FromSeconds(-1)));

        var expected = TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(80);
        Assert.Equal(expected, engine.WorkRemaining);
        clock.Advance(TimeSpan.FromSeconds(10));
        engine.Tick(TestData.Active());
        Assert.Equal(expected - TimeSpan.FromSeconds(10), engine.WorkRemaining);

        engine.StartRestNow();
        Assert.False(engine.Delay(TimeSpan.FromMinutes(1)));

        var maximumEngine = new ReminderEngine(
            TestData.Settings(workTicks: TimeSpan.MaxValue.Ticks),
            clock);
        Assert.False(maximumEngine.Delay(TimeSpan.FromTicks(1)));
        Assert.Equal(TimeSpan.MaxValue, maximumEngine.WorkRemaining);
    }

    [Fact]
    public void ResetWork_RestoresFullDurationWithoutChangingRunningOrPausedState()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.Start();
        clock.Advance(TimeSpan.FromSeconds(30));
        engine.Tick(TestData.Active());

        Assert.True(engine.ResetWork());
        Assert.Equal(ReminderPhase.WorkRunning, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(10));
        engine.Tick(TestData.Active());
        engine.Pause();
        Assert.True(engine.ResetWork());
        Assert.Equal(ReminderPhase.WorkPaused, engine.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);

        clock.Advance(TimeSpan.FromSeconds(10));
        engine.Tick(TestData.Active());
        Assert.Equal(TimeSpan.FromMinutes(10), engine.WorkRemaining);
    }

    [Fact]
    public void ResetWork_UsesLatestConfiguredDuration()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.UpdateSettings(TestData.Settings(workTicks: TimeSpan.FromMinutes(20).Ticks));

        Assert.True(engine.ResetWork());
        Assert.Equal(TimeSpan.FromMinutes(20), engine.WorkRemaining);
    }

    [Fact]
    public void ResetWork_IsRejectedDuringRest()
    {
        var clock = new FakeClock();
        var engine = new ReminderEngine(TestData.Settings(), clock);
        engine.StartRestNow();

        Assert.False(engine.ResetWork());
        Assert.Equal(ReminderPhase.Resting, engine.Phase);
        Assert.Equal(TimeSpan.Zero, engine.WorkRemaining);
    }

    [Fact]
    public void Defaults_AreTwentyFiveMinutesWorkAndThreeMinutesRest()
    {
        var clock = new FakeClock();
        var settings = new ReminderSettings();
        var engine = new ReminderEngine(settings, clock);

        Assert.Equal(TimeSpan.FromMinutes(25), settings.WorkDuration);
        Assert.Equal(TimeSpan.FromMinutes(3), settings.RestDuration);
        Assert.False(settings.AutoStartWorkAfterRest);
        Assert.Equal(0.78, settings.FloatingWindowOpacity);
        Assert.Equal(UiLanguage.SimplifiedChinese, settings.UiLanguage);
        Assert.Equal(TimeSpan.FromMinutes(25), engine.WorkRemaining);

        engine.StartRestNow();
        Assert.Equal(TimeSpan.FromMinutes(3), engine.RestRemaining);
        Assert.Equal(TimeSpan.FromMinutes(25).Ticks, new PersistentState().WorkRemainingTicks);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SettingsValidation_RejectsNonPositiveWorkDuration(long ticks)
    {
        var settings = new ReminderSettings { WorkDurationTicks = ticks };
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate());
    }

    [Fact]
    public void SettingsValidation_RejectsOtherInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { RestDurationTicks = 0 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { FloatingWindowOpacity = 0.19 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { FloatingWindowOpacity = 1.01 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { DailyEarlyUnlockLimit = -1 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { RestLockMode = (RestLockMode)999 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ReminderSettings { UiLanguage = (UiLanguage)999 }.Validate());
    }
}
