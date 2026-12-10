using Microsoft.Win32;

namespace ScreenReminder.Windows.Platform;

public static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "ScreenReminder";

    public static void Apply(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
        if (enabled)
        {
            string path = Environment.ProcessPath ?? throw new InvalidOperationException("The program path could not be determined.");
            key.SetValue(ValueName, $"\"{path}\" --minimized", RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(ValueName, false);
        }
    }
}
