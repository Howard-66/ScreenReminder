using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ScreenReminder.Windows.UI;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private bool _disposed;
    private readonly ToolStripMenuItem _startPause = new("暂停");
    private readonly ToolStripMenuItem _resetWork = new("重置工作时间");
    private readonly ToolStripMenuItem _restNow = new("立即休息");
    private readonly ToolStripMenuItem _delay = new("延迟下一次休息");
    private readonly ToolStripMenuItem _settings = new("设置");
    private readonly ToolStripMenuItem _exit = new("退出");

    public TrayIconService()
    {
        _startPause.Click += (_, _) => StartPauseRequested?.Invoke(this, EventArgs.Empty);
        _resetWork.Click += (_, _) => ResetWorkRequested?.Invoke(this, EventArgs.Empty);
        _restNow.Click += (_, _) => RestNowRequested?.Invoke(this, EventArgs.Empty);
        _settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        foreach (int minutes in new[] { 15, 30, 60, 120, 240 })
        {
            string label = minutes < 60 ? $"{minutes} 分钟" : $"{minutes / 60} 小时";
            var item = new ToolStripMenuItem(label, null, (_, _) => DelayRequested?.Invoke(this, new DelayRequestedEventArgs(TimeSpan.FromMinutes(minutes))));
            _delay.DropDownItems.Add(item);
        }
        _delay.DropDownItems.Add("自定义...", null, (_, _) => CustomDelayRequested?.Invoke(this, EventArgs.Empty));
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[] { _startPause, _resetWork, _restNow, _delay, new ToolStripSeparator(), _settings, _exit });
        _notifyIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "屏幕提醒",
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? StartPauseRequested;
    public event EventHandler? ResetWorkRequested;
    public event EventHandler? RestNowRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? ExitRequested;
    public event EventHandler? CustomDelayRequested;
    public event EventHandler<DelayRequestedEventArgs>? DelayRequested;

    public void UpdateDisplay(string status, bool isRunning, bool resting)
    {
        string text = $"屏幕提醒 - {status}";
        _notifyIcon.Text = text.Length <= 63 ? text : text[..63];
        _startPause.Text = isRunning ? "暂停" : "开始";
        _startPause.Enabled = !resting;
        _resetWork.Enabled = !resting;
        _restNow.Enabled = !resting;
        _delay.Enabled = !resting;
        _settings.Enabled = !resting;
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
