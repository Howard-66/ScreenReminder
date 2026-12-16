using Microsoft.Win32;

namespace ScreenReminder.Windows.Timing;

public sealed class PowerEventAdapter : IDisposable
{
    public PowerEventAdapter()
    {
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.SessionEnding += OnSessionEnding;
    }

    public event EventHandler? Suspended;
    public event EventHandler? Resumed;
    public event EventHandler? DisplaysChanged;
    public event EventHandler? SessionLocked;
    public event EventHandler? SessionUnlocked;
    public event EventHandler? SessionEnding;

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) Suspended?.Invoke(this, EventArgs.Empty);
        if (e.Mode == PowerModes.Resume) Resumed?.Invoke(this, EventArgs.Empty);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => DisplaysChanged?.Invoke(this, EventArgs.Empty);
    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
            SessionLocked?.Invoke(this, EventArgs.Empty);
        if (e.Reason == SessionSwitchReason.SessionUnlock)
            SessionUnlocked?.Invoke(this, EventArgs.Empty);
    }

    private void OnSessionEnding(object sender, SessionEndingEventArgs e) =>
        SessionEnding?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.SessionEnding -= OnSessionEnding;
    }
}
