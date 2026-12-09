using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ScreenReminder.Windows.Platform;

namespace ScreenReminder.Windows.UI;

public partial class RestWindow : Window
{
    private bool _allowClose;

    public RestWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ReassertTopmost();
    }

    public event EventHandler? UnlockRequested;

    public IntPtr Handle => new WindowInteropHelper(this).Handle;

    public void SetBackground(ImageSource? image)
    {
        BackgroundImage.Source = image;
        BackgroundImage.Visibility = image is null ? Visibility.Collapsed : Visibility.Visible;
    }

    public void UpdateDisplay(string countdown, int remainingUnlocks, bool isRestComplete)
    {
        CountdownText.Text = countdown;
        UnlockButton.Content = isRestComplete
            ? "进入工作模式"
            : $"提前解锁（今日剩余 {remainingUnlocks} 次）";
        UnlockButton.IsEnabled = isRestComplete || remainingUnlocks > 0;
    }

    public void ReassertTopmost()
    {
        if (Handle == IntPtr.Zero) return;
        NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    public void BringToFront()
    {
        ReassertTopmost();
        NativeMethods.SetForegroundWindow(Handle);
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e) => UnlockRequested?.Invoke(this, EventArgs.Empty);

    private void Window_Closing(object? sender, CancelEventArgs e) => e.Cancel = !_allowClose;

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F4 && Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
            e.Handled = true;
    }
}
