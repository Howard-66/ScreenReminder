using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ScreenReminder.Windows.Localization;
using ScreenReminder.Windows.Platform;

namespace ScreenReminder.Windows.UI;

public sealed class WorkEndingReminderWindow : Window
{
    private readonly DispatcherTimer _closeTimer = new() { Interval = TimeSpan.FromSeconds(3) };

    public WorkEndingReminderWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = 460;
        Height = 96;

        Content = new Border
        {
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x16, 0x1C, 0x25)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x45, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(28, 18, 28, 18),
            Child = new TextBlock
            {
                Text = UiStrings.Get("Reminder.WorkEndingSoon"),
                Foreground = Brushes.White,
                FontSize = 22,
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI")
            }
        };

        SourceInitialized += Window_SourceInitialized;
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            Close();
        };
        Closed += (_, _) => _closeTimer.Stop();
    }

    public void ShowCentered()
    {
        Show();

        var displays = DisplayManager.GetDisplays();
        if (displays.Count > 0)
        {
            var display = displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0];
            int width = (int)Math.Round(Width * display.ScaleX);
            int height = (int)Math.Round(Height * display.ScaleY);
            int x = display.Bounds.Left + (display.Bounds.Width - width) / 2;
            int y = display.Bounds.Top + (display.Bounds.Height - height) / 2;
            DisplayManager.SetPixelBounds(this, new NativeMethods.RECT
            {
                Left = x,
                Top = y,
                Right = x + width,
                Bottom = y + height
            });
        }

        _closeTimer.Start();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
    }
}
