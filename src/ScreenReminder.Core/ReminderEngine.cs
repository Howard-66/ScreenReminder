namespace ScreenReminder.Core;

public enum StateChangeKind
{
    Operation,
    Activity,
    Manual,
    Suspend,
    Resume,
    SessionLock,
    SessionUnlock
}

public sealed class ReminderEngine
{
    public static readonly TimeSpan WorkEndingReminderLeadTime = TimeSpan.FromMinutes(1);

    private readonly IClock _clock;
    private ReminderSettings _settings;
    private ReminderPhase _phase;
    private long _workRemainingTicks;
    private DateTimeOffset? _restEndsAtUtc;
    private bool _resumeWorkAfterRest;
    private RestLockMode _activeRestLockMode;
    private Guid? _restSessionId;
    private DateOnly _localUnlockDate;
    private int _usedEarlyUnlocks;
    private string? _overlayMonitorDeviceName;
    private int _overlayOffsetX;
    private int _overlayOffsetY;
    private TimeSpan? _lastWorkCheckpoint;
    private TimeSpan _waitingForActivitySince;
    private bool _isWaitingForActivity;
    private bool _activityDetectionFailed;
    private bool _isSuspended;
    private bool _isSessionLocked;
    private bool _workEndingReminderRaised;

    private bool IsWorkFrozen => _isSuspended || _isSessionLocked;

    public ReminderEngine(
        ReminderSettings settings,
        IClock clock,
        PersistentState? persistentState = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(clock);
        settings.Validate();
        _settings = settings.DeepCopy();
        _clock = clock;

        var state = persistentState?.DeepCopy() ?? new PersistentState();
        _phase = Enum.IsDefined(state.Phase) ? state.Phase : ReminderPhase.WorkPaused;
        _workRemainingTicks = persistentState is null
            ? settings.WorkDurationTicks
            : Math.Max(0, state.WorkRemainingTicks);
        _restEndsAtUtc = state.RestEndsAtUtc;
        _resumeWorkAfterRest = state.ResumeWorkAfterRest;
        _activeRestLockMode = Enum.IsDefined(state.ActiveRestLockMode)
            ? state.ActiveRestLockMode
            : RestLockMode.Standard;
        _restSessionId = state.RestSessionId;
        _overlayMonitorDeviceName = state.OverlayMonitorDeviceName;
        _overlayOffsetX = state.OverlayOffsetX;
        _overlayOffsetY = state.OverlayOffsetY;
        _isWaitingForActivity = _phase == ReminderPhase.WorkRunning &&
                                _settings.DynamicTimingEnabled &&
                                state.IsWaitingForActivity;
        _waitingForActivitySince = clock.Monotonic;

        var today = DateOnly.FromDateTime(clock.LocalNow.DateTime);
        _localUnlockDate = today;
        _usedEarlyUnlocks = state.LocalUnlockDate == today ? Math.Max(0, state.UsedEarlyUnlocks) : 0;

        if (_phase == ReminderPhase.Resting &&
            (_restEndsAtUtc is null || _restSessionId is null ||
             (_settings.AutoStartWorkAfterRest && _restEndsAtUtc <= clock.UtcNow)))
        {
            CompleteRestCore(userInitiated: false);
        }
        else
        {
            _lastWorkCheckpoint = _phase == ReminderPhase.WorkRunning && !_isWaitingForActivity
                ? clock.Monotonic
                : null;
        }
    }

    public event EventHandler? StateChanged;

    public event EventHandler<ReminderPhaseChangedEventArgs>? PhaseChanged;

    public event EventHandler? WorkEndingSoon;

    public ReminderPhase Phase => _phase;

    public TimeSpan WorkRemaining => TimeSpan.FromTicks(_workRemainingTicks);

    public DateTimeOffset? RestEndsAtUtc => _restEndsAtUtc;

    public TimeSpan RestRemaining => _restEndsAtUtc is { } end
        ? MaxZero(end - _clock.UtcNow)
        : TimeSpan.Zero;

    public bool IsRestComplete => _phase == ReminderPhase.Resting &&
                                  _restEndsAtUtc is { } end && end <= _clock.UtcNow;

    public Guid? RestSessionId => _restSessionId;

    public RestLockMode ActiveRestLockMode => _activeRestLockMode;

    public bool ResumeWorkAfterRest => _resumeWorkAfterRest;

    public int RemainingEarlyUnlocks => Math.Max(0, _settings.DailyEarlyUnlockLimit - _usedEarlyUnlocks);

    public int UsedEarlyUnlocks => _usedEarlyUnlocks;

    public DateOnly LocalUnlockDate => _localUnlockDate;

    public bool IsWaitingForActivity => _phase == ReminderPhase.WorkRunning && _isWaitingForActivity;

    public bool ActivityDetectionFailed => _activityDetectionFailed;

    public StateChangeKind NotificationKind { get; private set; } = StateChangeKind.Manual;

    public PersistentState State => ExportState();

    public ReminderSettings Settings => _settings.DeepCopy();

    public void Start()
    {
        if (_phase != ReminderPhase.WorkPaused || IsWorkFrozen) return;

        _phase = ReminderPhase.WorkRunning;
        _isWaitingForActivity = false;
        _activityDetectionFailed = false;
        _lastWorkCheckpoint = _clock.Monotonic;
        NotificationKind = StateChangeKind.Manual;
        RaiseStateChanged();
    }

    public void Pause()
    {
        if (_phase != ReminderPhase.WorkRunning || IsWorkFrozen) return;

        NotificationKind = StateChangeKind.Manual;
        AdvanceWorkCore(_clock.Monotonic);
        if (_phase != ReminderPhase.WorkRunning) return;

        _phase = ReminderPhase.WorkPaused;
        _isWaitingForActivity = false;
        _activityDetectionFailed = false;
        _lastWorkCheckpoint = null;
        RaiseStateChanged();
    }

    public bool StartRestNow()
    {
        if (_phase == ReminderPhase.Resting) return false;

        NotificationKind = StateChangeKind.Manual;
        if (_phase == ReminderPhase.WorkRunning && !IsWorkFrozen)
            AdvanceWorkCore(_clock.Monotonic);
        if (_phase == ReminderPhase.Resting) return false;

        EnterRest();
        RaiseStateChanged();
        return true;
    }

    public bool Delay(TimeSpan delay)
    {
        if (_phase == ReminderPhase.Resting || delay <= TimeSpan.Zero) return false;
        if (delay.Ticks > long.MaxValue - _workRemainingTicks) return false;

        NotificationKind = StateChangeKind.Manual;
        if (_phase == ReminderPhase.WorkRunning && !IsWorkFrozen)
            AdvanceWorkCore(_clock.Monotonic);
        if (_phase == ReminderPhase.Resting) return false;
        if (delay.Ticks > long.MaxValue - _workRemainingTicks) return false;

        _workRemainingTicks += delay.Ticks;
        if (_workRemainingTicks > WorkEndingReminderLeadTime.Ticks)
            _workEndingReminderRaised = false;
        RaiseStateChanged();
        return true;
    }

    public bool ResetWork()
    {
        if (_phase == ReminderPhase.Resting) return false;

        NotificationKind = StateChangeKind.Manual;
        if (_phase == ReminderPhase.WorkRunning && !IsWorkFrozen)
            AdvanceWorkCore(_clock.Monotonic);
        if (_phase == ReminderPhase.Resting) return false;

        _workRemainingTicks = _settings.WorkDurationTicks;
        _workEndingReminderRaised = false;
        RaiseStateChanged();
        return true;
    }

    public bool RestartWorkCycle()
    {
        if (_phase == ReminderPhase.Resting) return false;

        NotificationKind = StateChangeKind.Operation;
        _phase = ReminderPhase.WorkRunning;
        _workRemainingTicks = _settings.WorkDurationTicks;
        _workEndingReminderRaised = false;
        _isWaitingForActivity = false;
        _activityDetectionFailed = false;
        _lastWorkCheckpoint = _clock.Monotonic;
        RaiseStateChanged();
        return true;
    }

    public bool TryEarlyUnlock()
    {
        NotificationKind = StateChangeKind.Manual;
        RefreshUnlockDate();
        if (_phase != ReminderPhase.Resting || IsRestComplete || RemainingEarlyUnlocks <= 0) return false;

        _usedEarlyUnlocks++;
        CompleteRestCore(userInitiated: true);
        RaiseStateChanged();
        return true;
    }

    public bool TryStartWorkAfterRest()
    {
        NotificationKind = StateChangeKind.Manual;
        RefreshUnlockDate();
        if (!IsRestComplete) return false;

        CompleteRestCore(userInitiated: true, forceWorkRunning: true);
        RaiseStateChanged();
        return true;
    }

    public void Tick(ActivitySnapshot activitySnapshot)
    {
        RefreshUnlockDate();
        NotificationKind = StateChangeKind.Activity;
        if (_isSuspended)
        {
            RaiseStateChanged();
            return;
        }

        if (_phase == ReminderPhase.Resting)
        {
            if (_restEndsAtUtc is not { } end || _restSessionId is null ||
                (_settings.AutoStartWorkAfterRest && end <= _clock.UtcNow))
                CompleteRestCore(userInitiated: false);
            RaiseStateChanged();
            return;
        }

        if (_phase == ReminderPhase.WorkRunning && !_isSessionLocked)
        {
            if (_isWaitingForActivity)
                TryStartDynamicCountdown(_clock.Monotonic, activitySnapshot);
            else
                AdvanceWorkCore(_clock.Monotonic);
        }

        RaiseStateChanged();
    }

    public void UpdateSettings(ReminderSettings updated)
    {
        ArgumentNullException.ThrowIfNull(updated);
        var updatedCopy = updated.DeepCopy();
        updatedCopy.Validate();

        NotificationKind = StateChangeKind.Operation;
        RefreshUnlockDate();
        var now = _clock.Monotonic;
        bool dynamicTimingChanged = _settings.DynamicTimingEnabled != updatedCopy.DynamicTimingEnabled;
        if (_phase == ReminderPhase.WorkRunning && !IsWorkFrozen)
            AdvanceWorkCore(now);

        _settings = updatedCopy;
        _usedEarlyUnlocks = Math.Min(_usedEarlyUnlocks, Math.Max(0, updatedCopy.DailyEarlyUnlockLimit));

        if (dynamicTimingChanged)
        {
            _activityDetectionFailed = false;
            _isWaitingForActivity = _phase == ReminderPhase.WorkRunning && updatedCopy.DynamicTimingEnabled;
            _waitingForActivitySince = now;
            _lastWorkCheckpoint = _phase == ReminderPhase.WorkRunning &&
                                  !IsWorkFrozen &&
                                  !_isWaitingForActivity
                ? now
                : null;
        }

        RaiseStateChanged();
    }

    public void OnSystemSuspend()
    {
        if (_isSuspended) return;

        NotificationKind = StateChangeKind.Suspend;
        if (_phase == ReminderPhase.WorkRunning)
            AdvanceWorkCore(_clock.Monotonic);
        _isSuspended = true;
        _lastWorkCheckpoint = null;
        RaiseStateChanged();
    }

    public void OnSystemResume()
    {
        if (!_isSuspended) return;

        NotificationKind = StateChangeKind.Resume;
        _isSuspended = false;
        if (_phase == ReminderPhase.Resting &&
            (_restEndsAtUtc is not { } end || _restSessionId is null ||
             (_settings.AutoStartWorkAfterRest && end <= _clock.UtcNow)))
        {
            CompleteRestCore(userInitiated: false);
        }

        if (_isWaitingForActivity)
            _waitingForActivitySince = _clock.Monotonic;
        _lastWorkCheckpoint = _phase == ReminderPhase.WorkRunning && !_isWaitingForActivity && !_isSessionLocked
            ? _clock.Monotonic
            : null;
        RaiseStateChanged();
    }

    public void OnSessionLock()
    {
        if (_isSessionLocked) return;

        NotificationKind = StateChangeKind.SessionLock;
        if (_phase == ReminderPhase.WorkRunning)
            AdvanceWorkCore(_clock.Monotonic);
        _isSessionLocked = true;
        _lastWorkCheckpoint = null;
        RaiseStateChanged();
    }

    public void OnSessionUnlock()
    {
        if (!_isSessionLocked) return;

        NotificationKind = StateChangeKind.SessionUnlock;
        _isSessionLocked = false;
        if (_phase == ReminderPhase.WorkRunning && !_isSuspended && !_isWaitingForActivity)
            _lastWorkCheckpoint = _clock.Monotonic;
        RaiseStateChanged();
    }

    public PersistentState ExportState() => new()
    {
        Phase = _phase,
        WorkRemainingTicks = _workRemainingTicks,
        IsWaitingForActivity = _isWaitingForActivity,
        RestEndsAtUtc = _restEndsAtUtc,
        ResumeWorkAfterRest = _resumeWorkAfterRest,
        ActiveRestLockMode = _activeRestLockMode,
        RestSessionId = _restSessionId,
        LocalUnlockDate = _localUnlockDate,
        UsedEarlyUnlocks = _usedEarlyUnlocks,
        OverlayMonitorDeviceName = _overlayMonitorDeviceName,
        OverlayOffsetX = _overlayOffsetX,
        OverlayOffsetY = _overlayOffsetY,
        LastCheckpointUtc = _clock.UtcNow
    };

    private void AdvanceWorkCore(TimeSpan now)
    {
        if (_phase != ReminderPhase.WorkRunning || IsWorkFrozen || _isWaitingForActivity) return;
        if (_lastWorkCheckpoint is not { } start)
        {
            _lastWorkCheckpoint = now;
            return;
        }

        var elapsed = now - start;
        _lastWorkCheckpoint = now;
        if (elapsed <= TimeSpan.Zero) return;

        if (elapsed.Ticks >= _workRemainingTicks)
        {
            EnterRest();
            return;
        }

        _workRemainingTicks -= elapsed.Ticks;

        if (!_workEndingReminderRaised &&
            _workRemainingTicks > 0 &&
            _workRemainingTicks <= WorkEndingReminderLeadTime.Ticks)
        {
            _workEndingReminderRaised = true;
            WorkEndingSoon?.Invoke(this, EventArgs.Empty);
        }
    }

    private void TryStartDynamicCountdown(TimeSpan now, ActivitySnapshot activitySnapshot)
    {
        if (!activitySnapshot.IsAvailable)
        {
            _activityDetectionFailed = true;
            return;
        }

        _activityDetectionFailed = false;
        var inputAt = now - activitySnapshot.TimeSinceLastInput;
        if (inputAt < _waitingForActivitySince) return;

        _isWaitingForActivity = false;
        _lastWorkCheckpoint = inputAt;
        AdvanceWorkCore(now);
    }

    private void EnterRest()
    {
        var previous = _phase;
        _resumeWorkAfterRest = previous == ReminderPhase.WorkRunning;
        _phase = ReminderPhase.Resting;
        _workRemainingTicks = 0;
        _workEndingReminderRaised = false;
        _restEndsAtUtc = _clock.UtcNow + _settings.RestDuration;
        _activeRestLockMode = _settings.RestLockMode;
        _restSessionId = Guid.NewGuid();
        _lastWorkCheckpoint = null;
        _isWaitingForActivity = false;
        _activityDetectionFailed = false;
        PhaseChanged?.Invoke(this, new ReminderPhaseChangedEventArgs(previous, _phase, _restSessionId, _activeRestLockMode));
    }

    private void CompleteRestCore(bool userInitiated, bool forceWorkRunning = false)
    {
        var previous = _phase;
        var restSessionId = _restSessionId;
        _phase = forceWorkRunning || _resumeWorkAfterRest ? ReminderPhase.WorkRunning : ReminderPhase.WorkPaused;
        _workRemainingTicks = _settings.WorkDurationTicks;
        _workEndingReminderRaised = false;
        _restEndsAtUtc = null;
        _restSessionId = null;
        _isWaitingForActivity = _phase == ReminderPhase.WorkRunning &&
                                _settings.DynamicTimingEnabled &&
                                _settings.AutoStartWorkAfterRest &&
                                !userInitiated;
        _waitingForActivitySince = _clock.Monotonic;
        _activityDetectionFailed = false;
        _lastWorkCheckpoint = _phase == ReminderPhase.WorkRunning &&
                              !_isWaitingForActivity &&
                              !IsWorkFrozen
            ? _clock.Monotonic
            : null;
        PhaseChanged?.Invoke(this, new ReminderPhaseChangedEventArgs(previous, _phase, restSessionId, _activeRestLockMode));
    }

    private void RefreshUnlockDate()
    {
        var today = DateOnly.FromDateTime(_clock.LocalNow.DateTime);
        if (today == _localUnlockDate) return;
        _localUnlockDate = today;
        _usedEarlyUnlocks = 0;
    }

    private void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);

    private static TimeSpan MaxZero(TimeSpan value) => value < TimeSpan.Zero ? TimeSpan.Zero : value;
}
