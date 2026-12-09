namespace ScreenReminder.Windows.Platform;

public sealed class SingleInstanceService : IDisposable
{
    private readonly Mutex _mutex;

    public SingleInstanceService()
    {
        _mutex = new Mutex(true, @"Local\ScreenReminder.Main", out bool createdNew);
        IsPrimary = createdNew;
    }

    public bool IsPrimary { get; }

    public void Dispose()
    {
        if (IsPrimary)
            _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
