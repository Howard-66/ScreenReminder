namespace ScreenReminder.Core;

public sealed class UnlockPolicy
{
    private int _dailyLimit;

    public UnlockPolicy(int dailyLimit, DateOnly currentLocalDate, int usedCount = 0)
    {
        if (dailyLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyLimit));
        }

        if (usedCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(usedCount));
        }

        _dailyLimit = dailyLimit;
        CurrentLocalDate = currentLocalDate;
        UsedCount = usedCount;
    }

    public DateOnly CurrentLocalDate { get; private set; }

    public int UsedCount { get; private set; }

    public int DailyLimit => _dailyLimit;

    public int RemainingUnlocks => Math.Max(0, _dailyLimit - UsedCount);

    public bool RefreshDate(DateOnly currentLocalDate)
    {
        if (CurrentLocalDate == currentLocalDate)
        {
            return false;
        }

        CurrentLocalDate = currentLocalDate;
        UsedCount = 0;
        return true;
    }

    public void UpdateDailyLimit(int dailyLimit)
    {
        if (dailyLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyLimit));
        }

        _dailyLimit = dailyLimit;
    }

    public bool TryConsume(DateOnly currentLocalDate)
    {
        RefreshDate(currentLocalDate);

        if (UsedCount >= _dailyLimit)
        {
            return false;
        }

        UsedCount++;
        return true;
    }
}
