using ScreenReminder.Core;

namespace ScreenReminder.Windows.Persistence;

public sealed class JsonSettingsStore
{
    public ReminderSettings Load() => JsonStorage.Load(JsonStorage.SettingsPath, static () => new ReminderSettings());
    public void Save(ReminderSettings settings) => JsonStorage.Save(JsonStorage.SettingsPath, settings);
}
