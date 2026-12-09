using System.Windows;
using System.Windows.Threading;
using ScreenReminder.Core;
using ScreenReminder.Windows.Platform;
using ScreenReminder.Windows.UI;

namespace ScreenReminder.Windows.Locking;

public sealed class LockCoordinator : IDisposable
{
    private readonly List<RestWindow> _windows = new();
    private readonly KeyboardBlocker _keyboard = new();
    private readonly WatchdogSupervisor _watchdog = new();
    private readonly DispatcherTimer _monitor = new() { Interval = TimeSpan.FromMilliseconds(750) };
    private RestLockMode _mode;
    private string? _sessionId;
    private string _countdown = "00:00";
    private int _remainingUnlocks;
    private bool _isRestComplete;
    private bool _rebuilding;
    private bool _isActive;

    public LockCoordinator()
    {
        _monitor.Tick += (_, _) => MonitorLock();
    }

    public bool IsActive => _isActive;
    public event EventHandler? EarlyUnlockRequested;

    public void Enter(RestLockMode mode, string sessionId)
    {
        if (IsActive) return;
        _mode = mode;
        _sessionId = sessionId;
        _isActive = true;

        if (mode == RestLockMode.Enhanced)
        {
            try { _watchdog.Start(sessionId); } catch { }
        }

        RebuildWindows();
        _monitor.Start();
    }

    public void Update(string countdown, int remainingUnlocks, bool isRestComplete)
    {
        _countdown = countdown;
        _remainingUnlocks = remainingUnlocks;
        _isRestComplete = isRestComplete;
        foreach (var window in _windows)
            window.UpdateDisplay(countdown, remainingUnlocks, isRestComplete);
    }

    public void Rebuild()
    {
        if (!IsActive || string.IsNullOrEmpty(_sessionId)) return;
        RebuildWindows();
    }

    private void RebuildWindows()
    {
        if (_rebuilding || !IsActive) return;
        _rebuilding = true;
        try
        {
            var displays = DisplayManager.GetDisplays();
            if (displays.Count == 0) return;

            var replacements = displays.Select(display =>
            {
                var window = new RestWindow();
                window.SetBackground(DesktopBlurCapture.Capture(display));
                window.UpdateDisplay(_countdown, _remainingUnlocks, _isRestComplete);
                window.UnlockRequested += (_, _) => EarlyUnlockRequested?.Invoke(this, EventArgs.Empty);
                window.Deactivated += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    if (IsActive && _windows.Contains(window)) window.ReassertTopmost();
                });
                return (Display: display, Window: window);
            }).ToList();

            CloseWindows();
            _windows.AddRange(replacements.Select(replacement => replacement.Window));
            foreach (var replacement in replacements)
            {
                var window = replacement.Window;
                window.Show();
                DisplayManager.SetPixelBounds(window, replacement.Display.Bounds);
                window.ReassertTopmost();
            }

            try { _keyboard.Start(); } catch { }
            if (_mode == RestLockMode.Enhanced)
                _windows.FirstOrDefault()?.BringToFront();
        }
        catch
        {
        }
        finally
        {
            _rebuilding = false;
        }
    }

    private void MonitorLock()
    {
        if (!IsActive || _rebuilding || string.IsNullOrEmpty(_sessionId)) return;
        try
        {
            if (_windows.Count == 0)
            {
                RebuildWindows();
                return;
            }

            var actual = DisplayManager.GetDisplays();
            if (actual.Count == 0) return;

            var expected = new List<NativeMethods.RECT>();
            foreach (var window in _windows)
            {
                if (!DisplayManager.TryGetPixelBounds(window, out var bounds))
                {
                    RebuildWindows();
                    return;
                }
                expected.Add(bounds);
            }

            var current = actual.Select(d => d.Bounds).OrderBy(r => r.Left).ThenBy(r => r.Top).ToArray();
            var ordered = expected.OrderBy(r => r.Left).ThenBy(r => r.Top).ToArray();
            if (ordered.Length != current.Length || !ordered.SequenceEqual(current))
            {
                RebuildWindows();
                return;
            }

            if (_mode == RestLockMode.Enhanced)
            {
                try { _watchdog.Start(_sessionId); } catch { }
                foreach (var window in _windows)
                    window.ReassertTopmost();

                NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out uint foregroundProcess);
                if (foregroundProcess != Environment.ProcessId)
                    _windows.FirstOrDefault()?.BringToFront();
            }

            try { _keyboard.Start(); } catch { }
        }
        catch
        {
        }
    }

    public void Exit()
    {
        _isActive = false;
        _monitor.Stop();
        _watchdog.Stop();
        CloseWindows();
        _sessionId = null;
    }

    private void CloseWindows()
    {
        foreach (var window in _windows)
        {
            try { window.ForceClose(); }
            finally { window.SetBackground(null); }
        }
        _windows.Clear();
        _keyboard.Dispose();
    }

    public void Dispose() => Exit();
}
