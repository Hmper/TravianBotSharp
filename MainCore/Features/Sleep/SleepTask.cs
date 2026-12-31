using MainCore.Shared.Commands;

namespace MainCore.Features.Sleep;

[Handler]
public sealed partial class SleepTask(
    IDbContextFactory<AppDbContext> contextFactory,
    ChromeManager chromeManager,
    OpenBrowserCommand.Handler openBrowserCommand,
    CloseBrowserCommand.Handler closeBrowserCommand,
    SleepCommand.Handler sleepCommand)
{
    public sealed class Task(AccountId accountId) : AccountTask(accountId)
    {
        protected override string TaskName => nameof(SleepTask).Humanize();

        /// <summary>
        /// End of the running sleep. Kept until the browser is open again, so a pause or a failure
        /// while waking up continues the same sleep instead of starting a new one.
        /// </summary>
        public DateTime? SleepEnd { get; set; }
    }

    private async ValueTask<Result> HandleAsync(Task task, CancellationToken cancellationToken)
    {
        var browser = chromeManager.Get(task.AccountId);
        if (browser.IsInitialized)
        {
            await closeBrowserCommand.HandleAsync(new(browser), cancellationToken);
        }

        task.SleepEnd ??= GetSleepTime(task.AccountId);
        var result = await sleepCommand.HandleAsync(new(task.SleepEnd.Value), cancellationToken);
        if (result.IsFailed) return result;

        result = await openBrowserCommand.HandleAsync(new(browser), cancellationToken);
        if (result.IsFailed) return result;

        task.SleepEnd = null;
        return ReSchedule.Error(GetNextExecuteTime(task.AccountId));
    }

    private DateTime GetSleepTime(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        var sleepTime = context.ByName(
            accountId,
            AccountSettingEnums.SleepTimeMin,
            AccountSettingEnums.SleepTimeMax,
            60);
        var sleepEnd = DateTime.Now.AddSeconds(sleepTime);

        return sleepEnd;
    }

    private DateTime GetNextExecuteTime(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        var workTime = context.ByName(
            accountId,
            AccountSettingEnums.WorkTimeMin,
            AccountSettingEnums.WorkTimeMax,
            60);
        var sleepNext = DateTime.Now.AddSeconds(workTime);
        return sleepNext;
    }
}