using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using ScreenReminder.Core;
using ScreenReminder.Windows.Locking;
using ScreenReminder.Windows.Persistence;
using ScreenReminder.Windows.Platform;
using ScreenReminder.Windows.Timing;
using ScreenReminder.Windows.UI;

namespace ScreenReminder.Windows;

public sealed class AppCoordinator : IDisposable
{
    private readonly JsonSettingsStore _settingsStore = new();
    private readonly JsonStateStore _stateStore = new();
    private readonly IClock _clock = ScreenReminder.Core.SystemClock.Instance;
    private readonly Win32ActivityProbe _activityProbe = new();
    private readonly FloatingWindow _floating = new();
    private readonly TrayIconService _tray = new();
    private readonly LockCoordinator _lock = new();
    private readonly PowerEventAdapter _powerEvents = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private ReminderEngine _engine;
    private ReminderSettings _settings;
    private ReminderPhase _observedPhase;
    private SettingsWindow? _settingsWindow;
    private DateTimeOffset _lastCheckpoint;
    private string? _floatingDevice;
    private int _floatingX;
    private int _floatingY;
    private bool _exiting;

    public AppCoordinator()
    {
        _settings = _settingsStore.Load();
        _floating.Opacity = _settings.FloatingWindowOpacity;
        var state = _stateStore.Load();
        _floatingDevice = state.OverlayMonitorDeviceName;
        _floatingX = state.OverlayOffsetX;
        _floatingY = state.OverlayOffsetY;
        _engine = new ReminderEngine(_settings, _clock, state);
        _observedPhase = _engine.Phase;
        _lastCheckpoint = _clock.UtcNow;

        _timer.Tick += Timer_Tick;
        _floating.StartPauseRequested += (_, _) => ToggleStartPause();
        _floating.ResetWorkRequested += (_, _) => Execute(() => _engine.ResetWork());
        _floating.RestNowRequested += (_, _) => Execute(() => _engine.StartRestNow());
        _floating.SettingsRequested += (_, _) => ShowSettings();
        _floating.ExitRequested += (_, _) => ExitApplication();
        _floating.CustomDelayRequested += (_, _) => PromptCustomDelay(_floating);
        _floating.DelayRequested += (_, e) => Execute(() => _engine.Delay(e.Delay));
        _floating.PositionChanged += (_, _) => SaveFloatingPosition();
        _floating.Loaded += (_, _) => RestoreFloatingPosition();
        _tray.StartPauseRequested += (_, _) => ToggleStartPause();
        _tray.ResetWorkRequested += (_, _) => Execute(() => _engine.ResetWork());
        _tray.RestNowRequested += (_, _) => Execute(() => _engine.StartRestNow());
        _tray.SettingsRequested += (_, _) => ShowSettings();
        _tray.ExitRequested += (_, _) => ExitApplication();
        _tray.CustomDelayRequested += (_, _) => PromptCustomDelay(null);
        _tray.DelayRequested += (_, e) => Execute(() => _engine.Delay(e.Delay));
        _lock.EarlyUnlockRequested += (_, _) => HandleRestExitRequest();
        _powerEvents.Suspended += (_, _) => DispatcherInvoke(() =>
        {
            _engine.OnSystemSuspend();
            SaveStateSafely();
        });
        _powerEvents.Resumed += (_, _) => DispatcherInvoke(() =>
        {
            _engine.OnSystemResume();
            HandlePhaseTransition();
            if (_engine.Phase == ReminderPhase.Resting) _lock.Rebuild();
            UpdateDisplay();
        });
        _powerEvents.DisplaysChanged += (_, _) => DispatcherInvoke(() =>
        {
            if (_engine.Phase == ReminderPhase.Resting) _lock.Rebuild();
            else RestoreFloatingPosition();
        });
        _powerEvents.SessionUnlocked += (_, _) => DispatcherInvoke(() =>
        {
            if (_engine.Phase == ReminderPhase.Resting) _lock.Rebuild();
        });
        _powerEvents.SessionEnding += (_, _) => DispatcherInvoke(() =>
        {
            _timer.Stop();
            SaveStateSafely();
            _lock.Exit();
        });
    }

    public void Start(bool showSettings)
    {
        _floating.Show();
        RestoreFloatingPosition();
        _floating.Activate();
        if (_observedPhase == ReminderPhase.Resting)
            EnterRestLock();
        else
            UpdateDisplay();
        _timer.Start();
        if (showSettings && _observedPhase != ReminderPhase.Resting)
            ShowSettings();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        _engine.Tick(_activityProbe.Capture());
        HandlePhaseTransition();
        UpdateDisplay();
        if (_clock.UtcNow - _lastCheckpoint >= TimeSpan.FromSeconds(5))
            SaveStateSafely();
    }

    private void ToggleStartPause()
    {
        if (_engine.Phase == ReminderPhase.Resting) return;
        Execute(() =>
        {
            if (_engine.Phase == ReminderPhase.WorkRunning) _engine.Pause();
            else _engine.Start();
        });
    }

    private void Execute(Action action)
    {
        if (_engine.Phase == ReminderPhase.Resting) return;
        try
        {
            action();
            SaveState();
            HandlePhaseTransition(stateAlreadySaved: true);
            UpdateDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show("操作未能完成：" + ex.Message, "屏幕提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void HandlePhaseTransition(bool stateAlreadySaved = false)
    {
        var phase = _engine.Phase;
        var previousPhase = _observedPhase;
        if (phase == previousPhase) return;
        if (!stateAlreadySaved)
        {
            try { SaveState(); }
            catch { return; }
        }

        _observedPhase = phase;
        if (phase == ReminderPhase.Resting)
            EnterRestLock();
        else if (previousPhase == ReminderPhase.Resting)
            ExitRestLock();
    }

    private void EnterRestLock()
    {
        var sessionId = _engine.RestSessionId ?? throw new InvalidOperationException("休息会话标识缺失。");
        _settingsWindow?.Close();
        _floating.Hide();
        _lock.Update(FormatTime(_engine.RestRemaining), RemainingUnlocks(), _engine.IsRestComplete);
        _lock.Enter(_engine.ActiveRestLockMode, sessionId.ToString());
        _tray.UpdateDisplay("休息中", false, true);
    }

    private void ExitRestLock()
    {
        SaveStateSafely();
        _lock.Exit();
        if (!_floating.IsVisible) _floating.Show();
        RestoreFloatingPosition();
        _tray.UpdateDisplay("工作计时", _engine.Phase == ReminderPhase.WorkRunning, false);
    }

    private void HandleRestExitRequest()
    {
        if (_engine.Phase != ReminderPhase.Resting) return;
        bool isRestComplete = _engine.IsRestComplete;
        var owner = System.Windows.Application.Current.Windows.OfType<RestWindow>().FirstOrDefault();
        if (!isRestComplete)
        {
            int remaining = RemainingUnlocks();
            if (remaining <= 0) return;
            var answer = MessageBox.Show(owner, $"提前结束本次休息将消耗 1 次机会，今日剩余 {remaining} 次。\n\n确定提前解锁吗？", "确认提前解锁", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;
        }

        var before = _engine.ExportState();
        try
        {
            bool completed = isRestComplete ? _engine.TryStartWorkAfterRest() : _engine.TryEarlyUnlock();
            if (!completed) return;
            SaveState();
        }
        catch (Exception ex)
        {
            _engine = new ReminderEngine(_settings, _clock, before);
            MessageBox.Show(owner, "状态保存失败，仍保持休息：" + ex.Message, "无法离开休息模式", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            HandlePhaseTransition(stateAlreadySaved: true);
            UpdateDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, "状态已保存，但界面恢复失败：" + ex.Message, "屏幕提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private int RemainingUnlocks() => _engine.RemainingEarlyUnlocks;

    private void UpdateDisplay()
    {
        if (_engine.Phase == ReminderPhase.Resting)
        {
            _lock.Update(FormatTime(_engine.RestRemaining), RemainingUnlocks(), _engine.IsRestComplete);
            _tray.UpdateDisplay("休息中 " + FormatTime(_engine.RestRemaining), false, true);
            return;
        }

        string status = _engine.Phase == ReminderPhase.WorkPaused ? "已暂停"
            : _engine.ActivityDetectionFailed ? "活动检测不可用"
            : _engine.IsWaitingForActivity ? "等待键鼠活动"
            : "计时中";
        _floating.UpdateDisplay(FormatTime(_engine.WorkRemaining), status, _engine.Phase == ReminderPhase.WorkRunning);
        _floating.ReassertTopmost();
        _tray.UpdateDisplay(status + " " + FormatTime(_engine.WorkRemaining), _engine.Phase == ReminderPhase.WorkRunning, false);
    }

    private void ShowSettings()
    {
        if (_engine.Phase == ReminderPhase.Resting) return;
        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Activate();
            return;
        }
        var data = new SettingsData(TimeSpan.FromTicks(_settings.WorkDurationTicks), TimeSpan.FromTicks(_settings.RestDurationTicks),
            _settings.DynamicTimingEnabled, _settings.AutoStartWorkAfterRest, _settings.DailyEarlyUnlockLimit,
            _settings.RestLockMode == RestLockMode.Enhanced, _settings.LaunchAtStartup, _settings.FloatingWindowOpacity);
        _settingsWindow = new SettingsWindow(data);
        _settingsWindow.SaveRequested += SettingsWindow_SaveRequested;
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    private void SettingsWindow_SaveRequested(object? sender, SettingsSavedEventArgs e)
    {
        try
        {
            StartupRegistration.Apply(e.Data.LaunchAtWindowsStartup);
            var updated = new ReminderSettings
            {
                WorkDurationTicks = e.Data.WorkDuration.Ticks,
                RestDurationTicks = e.Data.RestDuration.Ticks,
                DynamicTimingEnabled = e.Data.DynamicTimingEnabled,
                AutoStartWorkAfterRest = e.Data.AutoStartWorkAfterRest,
                FloatingWindowOpacity = e.Data.FloatingWindowOpacity,
                DailyEarlyUnlockLimit = e.Data.DailyEarlyUnlockLimit,
                RestLockMode = e.Data.EnhancedLock ? RestLockMode.Enhanced : RestLockMode.Standard,
                LaunchAtStartup = e.Data.LaunchAtWindowsStartup
            };
            _settingsStore.Save(updated);
            _engine.UpdateSettings(updated);
            _settings = updated;
            _floating.Opacity = updated.FloatingWindowOpacity;
            SaveState();
            _settingsWindow?.Close();
            UpdateDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(_settingsWindow, "设置保存失败：" + ex.Message, "屏幕提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PromptCustomDelay(Window? owner)
    {
        if (_engine.Phase == ReminderPhase.Resting) return;
        var delay = CustomDelayWindow.Show(owner);
        if (delay.HasValue)
            Execute(() => _engine.Delay(delay.Value));
    }

    private void SaveFloatingPosition() => SaveStateSafely();

    private void CaptureFloatingPosition()
    {
        if (!_floating.IsVisible || !DisplayManager.TryGetPixelBounds(_floating, out var bounds)) return;
        int centerX = bounds.Left + bounds.Width / 2;
        int centerY = bounds.Top + bounds.Height / 2;
        var displays = DisplayManager.GetDisplays();
        if (displays.Count == 0) return;
        var display = displays.FirstOrDefault(d => centerX >= d.Bounds.Left && centerX < d.Bounds.Right && centerY >= d.Bounds.Top && centerY < d.Bounds.Bottom)
            ?? displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0];
        _floatingDevice = display.DeviceName;
        _floatingX = bounds.Left - display.Bounds.Left;
        _floatingY = bounds.Top - display.Bounds.Top;
    }

    private void RestoreFloatingPosition()
    {
        if (!_floating.IsVisible) return;
        var displays = DisplayManager.GetDisplays();
        if (displays.Count == 0) return;
        var display = displays.FirstOrDefault(d => string.Equals(d.DeviceName, _floatingDevice, StringComparison.OrdinalIgnoreCase))
            ?? displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0];
        _floating.Width = 168;
        _floating.Height = 71;
        int width = (int)Math.Round(_floating.Width * display.ScaleX);
        int height = (int)Math.Round(_floating.Height * display.ScaleY);
        int x = _floatingDevice is null ? display.WorkArea.Right - width - 20 : display.Bounds.Left + _floatingX;
        int y = _floatingDevice is null ? display.WorkArea.Top + 20 : display.Bounds.Top + _floatingY;
        x = Math.Clamp(x, display.WorkArea.Left, Math.Max(display.WorkArea.Left, display.WorkArea.Right - width));
        y = Math.Clamp(y, display.WorkArea.Top, Math.Max(display.WorkArea.Top, display.WorkArea.Bottom - height));
        DisplayManager.SetPixelBounds(_floating, new NativeMethods.RECT { Left = x, Top = y, Right = x + width, Bottom = y + height });
        _floating.ReassertTopmost();
    }

    private void SaveState()
    {
        CaptureFloatingPosition();
        var state = _engine.ExportState();
        state.OverlayMonitorDeviceName = _floatingDevice;
        state.OverlayOffsetX = _floatingX;
        state.OverlayOffsetY = _floatingY;
        _stateStore.Save(state);
        _lastCheckpoint = _clock.UtcNow;
    }

    private void SaveStateSafely()
    {
        try { SaveState(); }
        catch { }
    }

    private static string FormatTime(TimeSpan remaining)
    {
        long seconds = Math.Max(0, (long)Math.Ceiling(remaining.TotalSeconds));
        long hours = seconds / 3600;
        long minutes = seconds % 3600 / 60;
        seconds %= 60;
        return hours > 0 ? $"{hours}:{minutes:00}:{seconds:00}" : $"{minutes:00}:{seconds:00}";
    }

    private static void DispatcherInvoke(Action action) =>
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(action);

    private void ExitApplication()
    {
        if (_engine.Phase == ReminderPhase.Resting || _exiting) return;
        _exiting = true;
        _timer.Stop();
        SaveStateSafely();
        _settingsWindow?.Close();
        _floating.ForceClose();
        _tray.Dispose();
        _powerEvents.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    public void Dispose()
    {
        if (!_exiting)
            SaveStateSafely();
        _timer.Stop();
        _lock.Dispose();
        _tray.Dispose();
        _powerEvents.Dispose();
    }
}
