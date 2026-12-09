using ScreenReminder.Windows.Locking;
using ScreenReminder.Windows.Platform;

namespace ScreenReminder.Windows;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--watchdog", StringComparer.OrdinalIgnoreCase))
            return WatchdogSupervisor.RunWatchdogAsync(args).GetAwaiter().GetResult();

        using var singleInstance = new SingleInstanceService();
        if (!singleInstance.IsPrimary)
            return 0;

        App.RecoverRest = args.Contains("--recover-rest", StringComparer.OrdinalIgnoreCase);
        App.StartMinimized = args.Contains("--minimized", StringComparer.OrdinalIgnoreCase);
        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }
}
