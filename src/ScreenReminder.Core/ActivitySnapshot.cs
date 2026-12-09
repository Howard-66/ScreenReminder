namespace ScreenReminder.Core;

public readonly record struct ActivitySnapshot(bool IsAvailable, TimeSpan TimeSinceLastInput)
{
    public static ActivitySnapshot Unavailable => new(false, TimeSpan.Zero);

    public static ActivitySnapshot Available(TimeSpan timeSinceLastInput) =>
        new(true, timeSinceLastInput);
}
