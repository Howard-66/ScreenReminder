using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ScreenReminder.Windows.Localization;

namespace ScreenReminder.Windows.UI;

public static class AboutWindow
{
    private const string Author = "Howard Lau";
    private const string Email = "xxxxmouse@gmail.com";
    private const string RepositoryUrl = "https://github.com/Howard-66/ScreenReminder";

    public static void Show(Window? owner)
    {
        var panel = new StackPanel { Margin = new Thickness(28, 24, 28, 20) };
        panel.Children.Add(new TextBlock
        {
            Text = UiStrings.Get("App.Name"),
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x17, 0x20, 0x33))
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"v{GetVersion()}",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            Margin = new Thickness(0, 2, 0, 16)
        });
        panel.Children.Add(CreateRow(UiStrings.Get("About.Author"), Author));
        panel.Children.Add(CreateRow(UiStrings.Get("About.Email"), Email));
        panel.Children.Add(CreateLinkRow(UiStrings.Get("About.GitHub"), RepositoryUrl));
        panel.Children.Add(CreateRow(UiStrings.Get("About.License"), "MIT"));

        var close = new Button
        {
            Content = UiStrings.Get("About.Close"),
            Width = 96,
            Padding = new Thickness(6),
            Margin = new Thickness(0, 18, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true
        };
        panel.Children.Add(close);

        var window = new Window
        {
            Title = UiStrings.Get("About.Title"),
            Width = 420,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Owner = owner,
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF6, 0xFA)),
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/ScreenReminder.ico", UriKind.Absolute)),
            Content = panel
        };
        close.Click += (_, _) => window.Close();
        window.ShowDialog();
    }

    private static FrameworkElement CreateRow(string label, string value)
    {
        var row = CreateRowShell(label);
        row.Children.Add(new TextBlock { Text = value, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x17, 0x20, 0x33)) });
        return row;
    }

    private static FrameworkElement CreateLinkRow(string label, string url)
    {
        var row = CreateRowShell(label);
        var link = new Hyperlink(new Run(url)) { NavigateUri = new Uri(url) };
        link.RequestNavigate += (_, e) =>
        {
            try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
            catch { }
            e.Handled = true;
        };
        row.Children.Add(new TextBlock { FontSize = 13, Inlines = { link } });
        return row;
    }

    private static StackPanel CreateRowShell(string label)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        row.Children.Add(new TextBlock
        {
            Text = label,
            Width = 72,
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
        });
        return row;
    }

    private static string GetVersion()
    {
        string? informational = typeof(AboutWindow).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(informational)) return typeof(AboutWindow).Assembly.GetName().Version?.ToString() ?? "1.0.0";
        int plus = informational.IndexOf('+');
        return plus < 0 ? informational : informational[..plus];
    }
}
