using System.Globalization;
using System.Windows;
using System.Windows.Input;
using ScreenReminder.Core;
using ScreenReminder.Windows.Localization;

namespace ScreenReminder.Windows.UI;

public sealed record SettingsData(
    TimeSpan WorkDuration,
    TimeSpan RestDuration,
    bool DynamicTimingEnabled,
    bool AutoStartWorkAfterRest,
    int DailyEarlyUnlockLimit,
    bool EnhancedLock,
    bool LaunchAtWindowsStartup,
    double FloatingWindowOpacity,
    UiLanguage Language);

public sealed class SettingsSavedEventArgs : EventArgs
{
    public SettingsSavedEventArgs(SettingsData data) => Data = data;
    public SettingsData Data { get; }
}

public partial class SettingsWindow : Window
{
    private const int MaximumMinutes = 7 * 24 * 60;

    public SettingsWindow(SettingsData data)
    {
        InitializeComponent();
        WorkDurationTextBox.Text = FormatMinutes(data.WorkDuration);
        RestDurationTextBox.Text = FormatMinutes(data.RestDuration);
        UnlockLimitTextBox.Text = data.DailyEarlyUnlockLimit.ToString(CultureInfo.InvariantCulture);
        DynamicTimingCheckBox.IsChecked = data.DynamicTimingEnabled;
        AutoWorkAfterRestCheckBox.IsChecked = data.AutoStartWorkAfterRest;
        DynamicTimingCheckBox.IsEnabled = data.AutoStartWorkAfterRest;
        AutoStartCheckBox.IsChecked = data.LaunchAtWindowsStartup;
        LockModeComboBox.SelectedIndex = data.EnhancedLock ? 1 : 0;
        LanguageComboBox.SelectedIndex = data.Language == UiLanguage.English ? 1 : 0;
        OpacitySlider.Value = Math.Clamp(data.FloatingWindowOpacity, 0.2, 1);
        UpdateOpacityText();
    }

    public event EventHandler<SettingsSavedEventArgs>? SaveRequested;

    private void AutoWorkAfterRest_Changed(object sender, RoutedEventArgs e)
    {
        DynamicTimingCheckBox.IsEnabled = AutoWorkAfterRestCheckBox.IsChecked == true;
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) =>
        UpdateOpacityText();

    private void IntegerOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        foreach (char value in e.Text)
        {
            if (char.IsDigit(value)) continue;
            e.Handled = true;
            return;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadMinutes(WorkDurationTextBox.Text, out int workMinutes) ||
            !TryReadMinutes(RestDurationTextBox.Text, out int restMinutes))
        {
            MessageBox.Show(this, UiStrings.Format("Settings.InvalidDurations", MaximumMinutes),
                UiStrings.Get("Settings.InvalidTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!int.TryParse(UnlockLimitTextBox.Text, out int unlocks) || unlocks is < 0 or > 99)
        {
            MessageBox.Show(this, UiStrings.Get("Settings.InvalidUnlocks"),
                UiStrings.Get("Settings.InvalidTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var data = new SettingsData(
            TimeSpan.FromMinutes(workMinutes),
            TimeSpan.FromMinutes(restMinutes),
            DynamicTimingCheckBox.IsChecked == true,
            AutoWorkAfterRestCheckBox.IsChecked == true,
            unlocks,
            LockModeComboBox.SelectedIndex == 1,
            AutoStartCheckBox.IsChecked == true,
            OpacitySlider.Value,
            LanguageComboBox.SelectedIndex == 1 ? UiLanguage.English : UiLanguage.SimplifiedChinese);
        SaveRequested?.Invoke(this, new SettingsSavedEventArgs(data));
    }

    private void UpdateOpacityText()
    {
        if (OpacityValueText is not null)
            OpacityValueText.Text = $"{Math.Round(OpacitySlider.Value * 100):0}%";
    }

    private static string FormatMinutes(TimeSpan value) =>
        Math.Max(1, (int)Math.Round(value.TotalMinutes, MidpointRounding.AwayFromZero))
            .ToString(CultureInfo.InvariantCulture);

    private static bool TryReadMinutes(string value, out int minutes) =>
        int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes) &&
        minutes is >= 1 and <= MaximumMinutes;
}
