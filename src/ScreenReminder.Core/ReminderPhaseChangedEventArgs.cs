namespace ScreenReminder.Core;

public sealed class ReminderPhaseChangedEventArgs : EventArgs
{
    public ReminderPhaseChangedEventArgs(
        ReminderPhase previousPhase,
        ReminderPhase currentPhase,
        Guid? restSessionId,
        RestLockMode restLockMode)
    {
        PreviousPhase = previousPhase;
        CurrentPhase = currentPhase;
        RestSessionId = restSessionId;
        RestLockMode = restLockMode;
    }

    public ReminderPhase PreviousPhase { get; }

    public ReminderPhase CurrentPhase { get; }

    public Guid? RestSessionId { get; }

    public RestLockMode RestLockMode { get; }
}
