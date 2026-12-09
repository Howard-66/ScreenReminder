using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScreenReminder.Windows.Persistence;

internal static class JsonStorage
{
    internal static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenReminder");
    internal static readonly string SettingsPath = Path.Combine(DataDirectory, "settings.json");
    internal static readonly string StatePath = Path.Combine(DataDirectory, "state.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static T Load<T>(string path, Func<T> factory)
    {
        try { return LoadOrThrow<T>(path); }
        catch { return factory(); }
    }

    internal static T LoadOrThrow<T>(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
                ?? throw new JsonException("The state file contains null.");
        }
        catch
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path + ".bak"), Options)
                ?? throw new JsonException("The state backup contains null.");
        }
    }

    internal static void Save<T>(string path, T value)
    {
        Directory.CreateDirectory(DataDirectory);
        string temp = path + ".tmp";
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes);
            stream.Flush(true);
        }
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        File.Move(temp, path, true);
    }
}
