using MainCore.Features.Navigate;

namespace MainCore.Features.StartFarmList;

[Handler]
public sealed partial class StartFarmListTask(
    IDbContextFactory<AppDbContext> contextFactory,
    ILogger logger,
    ChromeManager chromeManager,
    AccountGuard accountGuard,
    ToFarmListPageCommand.Handler toFarmListPageCommand,
    StartActiveFarmlistCommand.Handler startActiveFarmlistCommand,
    StartAllFarmlistCommand.Handler startAllFarmlistCommand
    )
{
    public sealed class Task(AccountId accountId) : AccountTask(accountId)
    {
        protected override string TaskName => nameof(StartFarmListTask).Humanize();

        /// <summary>Lists already sent in the running round. A retry must not send them again.</summary>
        public HashSet<FarmId> SentFarms { get; } = [];
    }

    private async ValueTask<Result> HandleAsync(Task task, CancellationToken cancellationToken)
    {
        if (task.SentFarms.Count == 0 && !accountGuard.CanStartFarmRound(task.AccountId, DateTime.Now))
        {
            var tomorrow = DateTime.Today.AddDays(1) + (GetNextExecuteTime(task.AccountId) - DateTime.Now);
            logger.Information("Daily limit of farm rounds reached. Farming continues at {NextExecute}", tomorrow);
            return ReSchedule.Error(tomorrow);
        }

        var browser = chromeManager.Get(task.AccountId);
        Result result;
        result = await toFarmListPageCommand.HandleAsync(new(browser), cancellationToken);
        if (result.IsFailed) return result;

        if (UseStartAllButton(task.AccountId))
        {
            result = await startAllFarmlistCommand.HandleAsync(new(browser), cancellationToken);
            if (result.IsFailed) return result;
            accountGuard.AddFarmRound(task.AccountId, DateTime.Now);
        }
        else
        {
            var farmLists = GetActiveFarms(task.AccountId);
            if (farmLists.Count == 0)
            {
                logger.Information("No farmlist is active");
                return Skip.Error;
            }

            var isNewRound = task.SentFarms.Count == 0;
            result = await startActiveFarmlistCommand.HandleAsync(new(browser, farmLists, task.SentFarms), cancellationToken);
            if (isNewRound && task.SentFarms.Count > 0) accountGuard.AddFarmRound(task.AccountId, DateTime.Now);
            if (result.IsFailed) return result;
            task.SentFarms.Clear();
        }

        return ReSchedule.Error(GetNextExecuteTime(task.AccountId));
    }

    private bool UseStartAllButton(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        var useStartAllButton = context.BooleanByName(accountId, AccountSettingEnums.UseStartAllButton);
        return useStartAllButton;
    }

    private List<FarmId> GetActiveFarms(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        var farmLists = context.FarmLists
            .Where(x => x.AccountId == accountId.Value)
            .Where(x => x.IsActive)
            .Select(x => new FarmId(x.Id))
            .ToList();
        return farmLists;
    }

    private DateTime GetNextExecuteTime(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();

        var seconds = context.ByName(
            accountId,
            AccountSettingEnums.FarmIntervalMin,
            AccountSettingEnums.FarmIntervalMax);
        var nextExecute = DateTime.Now.AddSeconds(Math.Max(seconds, SafetyLimits.MinFarmIntervalSeconds));
        return nextExecute;
    }
}