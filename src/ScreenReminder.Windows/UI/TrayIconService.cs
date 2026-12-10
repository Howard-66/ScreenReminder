using System.Drawing;
using System.Windows.Forms;
using ScreenReminder.Windows.Localization;

namespace ScreenReminder.Windows.UI;

public sealed class TrayIconService : IDisposable
{
    private static readonly (string LabelKey, int Minutes)[] DelayOptions =
    {
        ("Menu.Delay15", 15),
        ("Menu.Delay30", 30),
        ("Menu.Delay1Hour", 60),
        ("Menu.Delay2Hours", 120),
        ("Menu.Delay4Hours", 240)
    };

    private readonly NotifyIcon _notifyIcon;
    private bool _disposed;
    private readonly ToolStripMenuItem _startPause = new(string.Empty);
    private readonly ToolStripMenuItem _resetWork = new(string.Empty);
    private readonly ToolStripMenuItem _restNow = new(string.Empty);
    private readonly ToolStripMenuItem _delay = new(string.Empty);
    private readonly ToolStripMenuItem _settings = new(string.Empty);
    private readonly ToolStripMenuItem _about = new(string.Empty);
    private readonly ToolStripMenuItem _exit = new(string.Empty);

    public TrayIconService()
    {
        _startPause.Click += (_, _) => StartPauseRequested?.Invoke(this, EventArgs.Empty);
        _resetWork.Click += (_, _) => ResetWorkRequested?.Invoke(this, EventArgs.Empty);
        _restNow.Click += (_, _) => RestNowRequested?.Invoke(this, EventArgs.Empty);
        _settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _about.Click += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);
        _exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        foreach (var (labelKey, minutes) in DelayOptions)
        {
            var item = new ToolStripMenuItem(string.Empty, null,
                (_, _) => DelayRequested?.Invoke(this, new DelayRequestedEventArgs(TimeSpan.FromMinutes(minutes))));
            item.Tag = labelKey;
            _delay.DropDownItems.Add(item);
        }
        var custom = new ToolStripMenuItem(string.Empty, null, (_, _) => CustomDelayRequested?.Invoke(this, EventArgs.Empty));
        custom.Tag = "Menu.CustomDelay";
        _delay.DropDownItems.Add(custom);
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[] { _startPause, _resetWork, _restNow, _delay, new ToolStripSeparator(), _settings, _about, _exit });
        _notifyIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = UiStrings.Get("App.Name"),
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        ApplyLanguage();
    }

    public event EventHandler? StartPauseRequested;
    public event EventHandler? ResetWorkRequested;
    public event EventHandler? RestNowRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? AboutRequested;
    public event EventHandler? ExitRequested;
    public event EventHandler? CustomDelayRequested;
    public event EventHandler<DelayRequestedEventArgs>? DelayRequested;

    public void ApplyLanguage()
    {
        _resetWork.Text = UiStrings.Get("Menu.ResetWork");
        _restNow.Text = UiStrings.Get("Menu.RestNow");
        _delay.Text = UiStrings.Get("Menu.DelayNextRest");
        _settings.Text = UiStrings.Get("Menu.Settings");
        _about.Text = UiStrings.Get("Menu.About");
        _exit.Text = UiStrings.Get("Menu.Exit");
        foreach (ToolStripItem item in _delay.DropDownItems)
        {
            if (item.Tag is string key)
                item.Text = UiStrings.Get(key);
        }
    }

    public void UpdateDisplay(string status, bool isRunning, bool resting)
    {
        string text = UiStrings.Format("Tray.Tooltip", status);
        _notifyIcon.Text = text.Length <= 63 ? text : text[..63];
        _startPause.Text = UiStrings.Get(isRunning ? "Menu.Pause" : "Menu.Start");
        _startPause.Enabled = !resting;
        _resetWork.Enabled = !resting;
        _restNow.Enabled = !resting;
        _delay.Enabled = !resting;
        _settings.Enabled = !resting;
        _about.Enabled = !resting;
        _exit.Enabled = !resting;
    }

    private static Icon LoadTrayIcon()
    {
        using var stream = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/ScreenReminder.ico", UriKind.Absolute))!.Stream;
        using var icon = new Icon(stream, SystemInformation.SmallIconSize.Width, SystemInformation.SmallIconSize.Height);
        return (Icon)icon.Clone();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Icon?.Dispose();
        _notifyIcon.Dispose();
    }
}
