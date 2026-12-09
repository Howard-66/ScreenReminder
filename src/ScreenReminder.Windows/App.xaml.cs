using System.Windows;

namespace ScreenReminder.Windows;

public partial class App : Application
{
    private AppCoordinator? _coordinator;

    public static bool RecoverRest { get; set; }
    public static bool StartMinimized { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _coordinator = new AppCoordinator();
        _coordinator.Start(!StartMinimized && !RecoverRest);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _coordinator?.Dispose();
        base.OnExit(e);
    }
}
