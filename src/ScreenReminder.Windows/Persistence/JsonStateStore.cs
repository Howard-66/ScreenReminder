using ScreenReminder.Core;

namespace ScreenReminder.Windows.Persistence;

public sealed class JsonStateStore
{
    public PersistentState Load() => JsonStorage.Load(JsonStorage.StatePath, static () => new PersistentState());
    public void Save(PersistentState state) => JsonStorage.Save(JsonStorage.StatePath, state);
}
