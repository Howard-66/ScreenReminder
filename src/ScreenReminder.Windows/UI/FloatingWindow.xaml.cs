using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using ScreenReminder.Windows.Localization;
using ScreenReminder.Windows.Platform;

namespace ScreenReminder.Windows.UI;

public sealed class DelayRequestedEventArgs : EventArgs
{
    public DelayRequestedEventArgs(TimeSpan delay) => Delay = delay;
    public TimeSpan Delay { get; }
}

public partial class FloatingWindow : Window
{
    private bool _allowClose;

    public FloatingWindow()
    {
        InitializeComponent();
    }

    public event EventHandler? StartPauseRequested;
    public event EventHandler? ResetWorkRequested;
    public event EventHandler? RestNowRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? AboutRequested;
    public event EventHandler? ExitRequested;
    public event EventHandler? CustomDelayRequested;
    public event EventHandler? PositionChanged;
    public event EventHandler<DelayRequestedEventArgs>? DelayRequested;

    public void UpdateDisplay(string countdown, string status, bool isRunning)
    {
        CountdownText.Text = countdown;
        StatusText.Text = status;
        StartPauseMenuItem.Header = UiStrings.Get(isRunning ? "Menu.Pause" : "Menu.Start");
    }

    public void SetControlsEnabled(bool enabled)
    {
        if (ContextMenu is not null)
            ContextMenu.IsEnabled = enabled;
    }

    public void ReassertTopmost()
    {
        Topmost = true;
        var handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
            NativeMethods.SetWindowPos(handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
        ReassertTopmost();
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => e.Cancel = !_allowClose;

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
            PositionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Border_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
        PositionChanged?.Invoke(this, EventArgs.Empty);

    private void StartPause_Click(object sender, RoutedEventArgs e) => StartPauseRequested?.Invoke(this, EventArgs.Empty);
    private void ResetWork_Click(object sender, RoutedEventArgs e) => ResetWorkRequested?.Invoke(this, EventArgs.Empty);
    private void RestNow_Click(object sender, RoutedEventArgs e) => RestNowRequested?.Invoke(this, EventArgs.Empty);
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    private void About_Click(object sender, RoutedEventArgs e) => AboutRequested?.Invoke(this, EventArgs.Empty);
    private void Exit_Click(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this, EventArgs.Empty);
    private void CustomDelay_Click(object sender, RoutedEventArgs e) => CustomDelayRequested?.Invoke(this, EventArgs.Empty);

    private void Delay_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && double.TryParse(item.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double minutes))
            DelayRequested?.Invoke(this, new DelayRequestedEventArgs(TimeSpan.FromMinutes(minutes)));
    }
}
