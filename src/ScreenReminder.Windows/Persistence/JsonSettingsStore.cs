using ScreenReminder.Core;

namespace ScreenReminder.Windows.Persistence;

public sealed class JsonSettingsStore
{
    public bool Exists() => File.Exists(JsonStorage.SettingsPath) || File.Exists(JsonStorage.SettingsPath + ".bak");
    public ReminderSettings Load() => JsonStorage.Load(JsonStorage.SettingsPath, static () => new ReminderSettings());
    public void Save(ReminderSettings settings) => JsonStorage.Save(JsonStorage.SettingsPath, settings);
}
