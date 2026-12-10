using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenReminder.Core;

namespace ScreenReminder.Windows.UI;

public static class LanguageSelectionWindow
{
    public static UiLanguage Show()
    {
        UiLanguage? chosen = null;
        var chinese = CreateOption("简体中文", "Chinese interface");
        var english = CreateOption("English", "英文界面");
        UiLanguage fallback = DetectSystemLanguage();
        (fallback == UiLanguage.English ? english : chinese).IsDefault = true;

        var panel = new StackPanel { Margin = new Thickness(28, 24, 28, 24) };
        panel.Children.Add(new TextBlock
        {
            Text = "请选择界面语言",
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x17, 0x20, 0x33))
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Choose your interface language",
            FontSize = 16,
            Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
            Margin = new Thickness(0, 4, 0, 18)
        });
        panel.Children.Add(chinese);
        panel.Children.Add(english);
        panel.Children.Add(new TextBlock
        {
            Text = "稍后可在设置中更改 · You can change this later in Settings.",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            Margin = new Thickness(0, 16, 0, 0)
        });

        var window = new Window
        {
            Title = "屏幕提醒 · Screen Reminder",
            Width = 460,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF6, 0xFA)),
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/ScreenReminder.ico", UriKind.Absolute)),
            Content = panel
        };
        chinese.Click += (_, _) => Select(UiLanguage.SimplifiedChinese);
        english.Click += (_, _) => Select(UiLanguage.English);
        window.ShowDialog();
        return chosen ?? fallback;

        void Select(UiLanguage language)
        {
            chosen = language;
            window.Close();
        }
    }

    private static Button CreateOption(string primary, string secondary)
    {
        var content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        content.Children.Add(new TextBlock
        {
            Text = primary,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        content.Children.Add(new TextBlock
        {
            Text = secondary,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0)
        });
        return new Button
        {
            Content = content,
            Height = 64,
            Margin = new Thickness(0, 0, 0, 10),
            Cursor = System.Windows.Input.Cursors.Hand
        };
    }

    private static UiLanguage DetectSystemLanguage() =>
        string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase)
            ? UiLanguage.SimplifiedChinese
            : UiLanguage.English;
}
