using System.Collections.Concurrent;

namespace MainCore.Services;

public sealed record AccountUsage(DateOnly Day, TimeSpan Online, int PageLoads, int FarmRounds, int Logins);

/// <summary>
/// Decides whether an account may act: the hold, the daily budget, the night rest and the circuit breaker.
/// Everything that must survive a restart is stored as rows of the account settings,
/// because an existing database does not get new tables.
/// </summary>
[RegisterSingleton<AccountGuard>]
public sealed class AccountGuard(IDbContextFactory<AppDbContext> contextFactory, RxQueue rxQueue)
{
    public const int MaxFailures = 3;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(30);

    public const int MaxRuns = 30;
    public static readonly TimeSpan RunWindow = TimeSpan.FromMinutes(10);

    // the first login of the day and three more
    public const int MaxLogins = 4;

    private readonly Lock _lock = new();
    private readonly ConcurrentDictionary<(AccountId, string), Queue<DateTime>> _events = [];

    #region hold

    public HoldReasonEnums GetHold(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        return (HoldReasonEnums)context.ByName(accountId, AccountSettingEnums.HoldReason);
    }

    public void Hold(AccountId accountId, HoldReasonEnums reason)
    {
        Save(accountId, new() { { AccountSettingEnums.HoldReason, (int)reason } });
        rxQueue.Enqueue(new AccountHeld(accountId, reason));
        rxQueue.Enqueue(new UsageModified(accountId));
    }

    /// <summary>Only for an explicit decision of the user.</summary>
    public void Release(AccountId accountId)
    {
        foreach (var key in _events.Keys.Where(x => x.Item1 == accountId))
        {
            _events.TryRemove(key, out _);
        }

        Save(accountId, new()
        {
            { AccountSettingEnums.HoldReason, (int)HoldReasonEnums.None },
            { AccountSettingEnums.UsageLogins, 0 },
        });
        rxQueue.Enqueue(new UsageModified(accountId));
    }

    #endregion hold

    #region daily budget

    public AccountUsage GetUsage(AccountId accountId, DateTime now)
    {
        using var context = contextFactory.CreateDbContext();
        return GetUsage(context, accountId, now);
    }

    public void AddActivity(AccountId accountId, TimeSpan online, int pageLoads, DateTime now)
    {
        Update(accountId, now, x => x with { Online = x.Online + online, PageLoads = x.PageLoads + pageLoads });
        rxQueue.Enqueue(new UsageModified(accountId));
    }

    /// <summary>Records one more login. False when the account already used all logins of the day.</summary>
    public bool TryAddLogin(AccountId accountId, DateTime now)
    {
        if (GetUsage(accountId, now).Logins >= MaxLogins) return false;
        Update(accountId, now, x => x with { Logins = x.Logins + 1 });
        return true;
    }

    public bool CanStartFarmRound(AccountId accountId, DateTime now)
    {
        using var context = contextFactory.CreateDbContext();
        var limit = GetSetting(context, accountId, AccountSettingEnums.MaxFarmRounds, 1, SafetyLimits.MaxFarmRounds);
        return GetUsage(context, accountId, now).FarmRounds < limit;
    }

    public void AddFarmRound(AccountId accountId, DateTime now)
    {
        Update(accountId, now, x => x with { FarmRounds = x.FarmRounds + 1 });
        rxQueue.Enqueue(new UsageModified(accountId));
    }

    /// <summary>
    /// When the account has to rest at the given time, returns when the rest ends. Otherwise null.
    /// </summary>
    public DateTime? GetRestEnd(AccountId accountId, DateTime at)
    {
        using var context = contextFactory.CreateDbContext();
        var usage = GetUsage(context, accountId, at);
        var maxOnline = TimeSpan.FromHours(GetSetting(context, accountId, AccountSettingEnums.MaxOnlineHours, 1, SafetyLimits.MaxOnlineHours));
        var nightStart = GetSetting(context, accountId, AccountSettingEnums.NightRestStart, 0, 23);
        var nightHours = GetSetting(context, accountId, AccountSettingEnums.NightRestHours, 0, SafetyLimits.MaxNightRestHours);

        var end = at;
        if (usage.Online >= maxOnline)
        {
            end = at.Date.AddDays(1).AddMinutes(GetNightOffset(accountId, at.Date.AddDays(1)));
        }

        if (GetNightRestEnd(accountId, end, nightStart, nightHours) is { } nightEnd) end = nightEnd;
        return end > at ? end : null;
    }

    private static DateTime? GetNightRestEnd(AccountId accountId, DateTime at, int startHour, int hours)
    {
        if (hours == 0) return null;

        // the rest that started yesterday can still be running
        foreach (var day in new[] { at.Date.AddDays(-1), at.Date })
        {
            var start = day.AddHours(startHour).AddMinutes(GetNightOffset(accountId, day));
            var end = start.AddHours(hours);
            if (at >= start && at < end) return end;
        }
        return null;
    }

    /// <summary>0 to 59 minutes, stable within a day, so that accounts do not all stop and start at once.</summary>
    private static int GetNightOffset(AccountId accountId, DateTime day) => (int)(((uint)accountId.Value * 7919u + (uint)DateOnly.FromDateTime(day).DayNumber * 104729u) % 60u);

    #endregion daily budget

    #region circuit breaker

    /// <summary>Records a failed attempt. True when there were too many in a short time.</summary>
    public bool AddFailure(AccountId accountId, DateTime now) => AddEvent(accountId, "failure", now, FailureWindow, MaxFailures);

    /// <summary>Records that a task ran. True when the same task ran too often in a short time.</summary>
    public bool AddRun(AccountId accountId, BaseTask task, DateTime now) => AddEvent(accountId, $"{task.GetType().FullName} {task.Key}", now, RunWindow, MaxRuns);

    private bool AddEvent(AccountId accountId, string name, DateTime now, TimeSpan window, int max)
    {
        var events = _events.GetOrAdd((accountId, name), _ => new());
        lock (events)
        {
            events.Enqueue(now);
            while (events.Peek() < now - window) events.Dequeue();
            return events.Count >= max;
        }
    }

    #endregion circuit breaker

    private static int GetSetting(AppDbContext context, AccountId accountId, AccountSettingEnums setting, int min, int max)
    {
        var value = context.AccountsSetting
            .Where(x => x.AccountId == accountId.Value && x.Setting == setting)
            .Select(x => (int?)x.Value)
            .FirstOrDefault();
        return Math.Clamp(value ?? AppDbContext.AccountDefaultSettings[setting], min, max);
    }

    private static readonly List<AccountSettingEnums> _usageSettings =
    [
        AccountSettingEnums.UsageDay,
        AccountSettingEnums.UsageOnlineSeconds,
        AccountSettingEnums.UsagePageLoads,
        AccountSettingEnums.UsageFarmRounds,
        AccountSettingEnums.UsageLogins,
    ];

    private static AccountUsage GetUsage(AppDbContext context, AccountId accountId, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var values = context.AccountsSetting
            .Where(x => x.AccountId == accountId.Value && _usageSettings.Contains(x.Setting))
            .ToDictionary(x => x.Setting, x => x.Value);

        if (values.GetValueOrDefault(AccountSettingEnums.UsageDay) != today.DayNumber) return new(today, TimeSpan.Zero, 0, 0, 0);

        return new(
            today,
            TimeSpan.FromSeconds(values.GetValueOrDefault(AccountSettingEnums.UsageOnlineSeconds)),
            values.GetValueOrDefault(AccountSettingEnums.UsagePageLoads),
            values.GetValueOrDefault(AccountSettingEnums.UsageFarmRounds),
            values.GetValueOrDefault(AccountSettingEnums.UsageLogins));
    }

    private void Update(AccountId accountId, DateTime now, Func<AccountUsage, AccountUsage> change)
    {
        lock (_lock)
        {
            using var context = contextFactory.CreateDbContext();
            var usage = change(GetUsage(context, accountId, now));
            context.SaveAccountSetting(accountId, new()
            {
                { AccountSettingEnums.UsageDay, usage.Day.DayNumber },
                { AccountSettingEnums.UsageOnlineSeconds, (int)usage.Online.TotalSeconds },
                { AccountSettingEnums.UsagePageLoads, usage.PageLoads },
                { AccountSettingEnums.UsageFarmRounds, usage.FarmRounds },
                { AccountSettingEnums.UsageLogins, usage.Logins },
            });
        }
    }

    private void Save(AccountId accountId, Dictionary<AccountSettingEnums, int> settings)
    {
        lock (_lock)
        {
            using var context = contextFactory.CreateDbContext();
            context.SaveAccountSetting(accountId, settings);
        }
    }
}
