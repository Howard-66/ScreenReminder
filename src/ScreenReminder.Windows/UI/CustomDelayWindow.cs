using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ScreenReminder.Windows.Localization;

namespace ScreenReminder.Windows.UI;

public static class CustomDelayWindow
{
    public static TimeSpan? Show(Window? owner)
    {
        var input = new TextBox { Text = "45", Width = 180, Padding = new Thickness(8), FontSize = 15 };
        var confirm = new Button { Content = UiStrings.Get("Delay.Confirm"), Width = 88, Padding = new Thickness(6), Margin = new Thickness(0, 0, 10, 0), IsDefault = true };
        var cancel = new Button { Content = UiStrings.Get("Settings.Cancel"), Width = 88, Padding = new Thickness(6), IsCancel = true };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        buttons.Children.Add(confirm);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = UiStrings.Get("Delay.Prompt"), FontSize = 16, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(input);
        panel.Children.Add(new TextBlock { Text = UiStrings.Get("Delay.Hint"), Foreground = System.Windows.Media.Brushes.Gray, Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(buttons);
        var window = new Window
        {
            Title = UiStrings.Get("Delay.Title"),
            Width = 340,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = owner,
            Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/ScreenReminder.ico", UriKind.Absolute)),
            Content = panel
        };
        TimeSpan? result = null;
        confirm.Click += (_, _) =>
        {
            if (!int.TryParse(input.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int minutes) || minutes is < 1 or > 10080)
            {
                MessageBox.Show(window, UiStrings.Get("Delay.Invalid"), UiStrings.Get("Delay.InvalidTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            result = TimeSpan.FromMinutes(minutes);
            window.DialogResult = true;
        };
        return window.ShowDialog() == true ? result : null;
    }
}
