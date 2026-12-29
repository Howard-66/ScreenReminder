using System.Globalization;
using ScreenReminder.Core;

namespace ScreenReminder.Windows.Localization;

public static class UiStrings
{
    private static readonly Dictionary<string, (string Chinese, string English)> Values = new()
    {
        ["App.Name"] = ("屏幕提醒", "Screen Reminder"),

        ["Menu.Start"] = ("开始", "Start"),
        ["Menu.Pause"] = ("暂停", "Pause"),
        ["Menu.ResetWork"] = ("重置工作时间", "Reset work time"),
        ["Menu.RestNow"] = ("立即休息", "Rest now"),
        ["Menu.DelayNextRest"] = ("延迟下一次休息", "Delay next rest"),
        ["Menu.Delay15"] = ("15 分钟", "15 minutes"),
        ["Menu.Delay30"] = ("30 分钟", "30 minutes"),
        ["Menu.Delay1Hour"] = ("1 小时", "1 hour"),
        ["Menu.Delay2Hours"] = ("2 小时", "2 hours"),
        ["Menu.Delay4Hours"] = ("4 小时", "4 hours"),
        ["Menu.CustomDelay"] = ("自定义...", "Custom..."),
        ["Menu.Settings"] = ("设置", "Settings"),
        ["Menu.About"] = ("关于", "About"),
        ["Menu.Exit"] = ("退出", "Exit"),

        ["About.Title"] = ("关于屏幕提醒", "About Screen Reminder"),
        ["About.Author"] = ("作者", "Author"),
        ["About.Email"] = ("邮箱", "Email"),
        ["About.GitHub"] = ("GitHub", "GitHub"),
        ["About.License"] = ("许可", "License"),
        ["About.Close"] = ("关闭", "Close"),

        ["Floating.WorkMode"] = ("工作模式", "Work mode"),
        ["Floating.Tooltip"] = ("拖动移动，右键打开菜单", "Drag to move, right-click for the menu"),

        ["Reminder.WorkEndingSoon"] = ("工作模式将在 1 分钟后结束", "Work mode ends in 1 minute"),

        ["Status.Running"] = ("计时中", "Counting down"),
        ["Status.Paused"] = ("已暂停", "Paused"),
        ["Status.WaitingForActivity"] = ("等待键鼠活动", "Waiting for input"),
        ["Status.ActivityUnavailable"] = ("活动检测不可用", "Input detection unavailable"),
        ["Status.Resting"] = ("休息中", "Resting"),
        ["Status.Working"] = ("工作计时", "Working"),
        ["Tray.Tooltip"] = ("屏幕提醒 - {0}", "Screen Reminder - {0}"),

        ["Rest.Title"] = ("休息模式", "Rest mode"),
        ["Rest.Subtitle"] = ("放松眼睛，起身活动一下", "Relax your eyes and move around"),
        ["Rest.Hint"] = ("休息结束后即可进入工作模式", "You can enter work mode once the rest ends"),
        ["Rest.EnterWork"] = ("进入工作模式", "Enter work mode"),
        ["Rest.EarlyUnlock"] = ("提前解锁（今日剩余 {0} 次）", "Unlock early ({0} left today)"),
        ["Rest.Limitation"] = ("应用层休息约束无法阻止 Windows 安全桌面、注销或关机",
            "This app-level rest lock cannot block the Windows secure desktop, logoff or shutdown"),

        ["Settings.Title"] = ("屏幕提醒设置", "Screen Reminder Settings"),
        ["Settings.HeaderHint"] = ("时长按分钟设置，从下一周期生效；其他选项保存后立即生效。",
            "Durations are set in minutes and apply from the next cycle; other options apply as soon as you save."),
        ["Settings.Language"] = ("界面语言", "Interface language"),
        ["Settings.SectionTime"] = ("时间", "Time"),
        ["Settings.WorkDuration"] = ("工作时长", "Work duration"),
        ["Settings.RestDuration"] = ("休息时长", "Rest duration"),
        ["Settings.DailyUnlocks"] = ("每日提前解锁", "Daily early unlocks"),
        ["Settings.UnitMinutes"] = ("分钟", "min"),
        ["Settings.UnitTimes"] = ("次", "times"),
        ["Settings.UnlockHint"] = ("提前解锁次数每日重置，0 表示禁用。",
            "The early-unlock quota resets daily; 0 disables it."),
        ["Settings.SectionRest"] = ("休息与计时", "Rest and timing"),
        ["Settings.AutoWorkAfterRest"] = ("休息结束后自动进入工作模式", "Enter work mode automatically when rest ends"),
        ["Settings.AutoWorkHint"] = ("关闭时，休息归零后等待你点击“进入工作模式”。",
            "When off, the rest screen waits for you to click \"Enter work mode\" after reaching zero."),
        ["Settings.DynamicTiming"] = ("启用动态计时", "Enable dynamic timing"),
        ["Settings.DynamicHint"] = ("自动进入工作后，等待首次键鼠活动再开始倒计时。",
            "After entering work automatically, the countdown starts on the first keyboard or mouse activity."),
        ["Settings.SectionFloating"] = ("悬浮窗", "Floating window"),
        ["Settings.OpacityHint"] = ("数值越低，浮窗越透明。", "A lower value makes the floating window more transparent."),
        ["Settings.SectionSystem"] = ("系统", "System"),
        ["Settings.LockMode"] = ("休息锁定强度", "Rest lock strength"),
        ["Settings.LockStandard"] = ("标准锁定（默认）", "Standard lock (default)"),
        ["Settings.LockEnhanced"] = ("增强锁定（异常退出自动恢复）", "Enhanced lock (recovers after an abnormal exit)"),
        ["Settings.LockHint"] = ("增强模式增加看门狗和置顶监控。", "Adds a watchdog and topmost monitoring."),
        ["Settings.AutoStart"] = ("登录 Windows 后自动启动", "Start automatically at sign-in"),
        ["Settings.Footer"] = ("标准与增强锁定均为应用层约束，无法阻止安全桌面、注销或关机。",
            "Both lock modes are application-level constraints and cannot block the secure desktop, logoff or shutdown."),
        ["Settings.Cancel"] = ("取消", "Cancel"),
        ["Settings.Save"] = ("保存", "Save"),
        ["Settings.InvalidDurations"] = ("工作时长和休息时长应为 1 到 {0} 分钟之间的整数。",
            "Work and rest durations must be whole minutes between 1 and {0}."),
        ["Settings.InvalidUnlocks"] = ("每日提前解锁次数应为 0 到 99 之间的整数。",
            "The daily early-unlock limit must be a whole number between 0 and 99."),
        ["Settings.InvalidTitle"] = ("设置无效", "Invalid settings"),

        ["Delay.Title"] = ("自定义延迟", "Custom delay"),
        ["Delay.Prompt"] = ("延迟多少分钟？", "How many minutes should the rest be delayed?"),
        ["Delay.Hint"] = ("可输入 1 到 10080 之间的整数。", "Enter a whole number between 1 and 10080."),
        ["Delay.Confirm"] = ("确定", "OK"),
        ["Delay.Invalid"] = ("请输入 1 到 10080 之间的整数分钟。", "Enter a whole number of minutes between 1 and 10080."),
        ["Delay.InvalidTitle"] = ("延迟无效", "Invalid delay"),

        ["Message.OperationFailed"] = ("操作未能完成：{0}", "The operation could not be completed: {0}"),
        ["Message.ConfirmEarlyUnlock"] = ("提前结束本次休息将消耗 1 次机会，今日剩余 {0} 次。\n\n确定提前解锁吗？",
            "Ending this rest early uses 1 unlock; {0} left today.\n\nUnlock early?"),
        ["Message.ConfirmEarlyUnlockTitle"] = ("确认提前解锁", "Confirm early unlock"),
        ["Message.SaveFailedKeepRest"] = ("状态保存失败，仍保持休息：{0}", "Saving the state failed, so the rest continues: {0}"),
        ["Message.CannotLeaveRestTitle"] = ("无法离开休息模式", "Cannot leave rest mode"),
        ["Message.SavedButInterfaceFailed"] = ("状态已保存，但界面恢复失败：{0}",
            "The state was saved, but the interface could not be restored: {0}"),
        ["Message.SettingsSaveFailed"] = ("设置保存失败：{0}", "Saving the settings failed: {0}"),
        ["Message.MissingRestSession"] = ("休息会话标识缺失。", "The rest session identifier is missing.")
    };

    private static ResourceDictionary? _applied;

    public static UiLanguage Language { get; private set; } = UiLanguage.SimplifiedChinese;

    public static string Get(string key) =>
        Values.TryGetValue(key, out var value)
            ? (Language == UiLanguage.English ? value.English : value.Chinese)
            : key;

    public static string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);

    public static void Apply(UiLanguage language)
    {
        Language = language;
        var resources = Application.Current?.Resources;
        if (resources is null) return;

        if (_applied is not null)
            resources.MergedDictionaries.Remove(_applied);

        _applied = new ResourceDictionary();
        foreach (var (key, value) in Values)
            _applied.Add(key, Language == UiLanguage.English ? value.English : value.Chinese);
        resources.MergedDictionaries.Add(_applied);
    }
}
