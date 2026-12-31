using MainCore.Features.Login;
using MainCore.Features.Sleep;
using MainCore.Features.Update;
using MainCore.Shared.Commands;

namespace MainCore.Shared.Behaviors
{
    public sealed class AccountTaskBehavior<TRequest, TResponse>(
        ILogger logger,
        ChromeManager chromeManager,
        TaskManager taskManager,
        OpenBrowserCommand.Handler openBrowserCommand,
        UpdateAccountInfoCommand.Handler updateAccountInfoCommand,
        UpdateDailyQuestCommand.Handler updateDailyQuestCommand,
        UpdateHeroLevelUpCommand.Handler updateHeroLevelUpCommand,
        UpdateAdventureCommand.Handler updateAdventureCommand)
            : Behavior<TRequest, TResponse>
                where TRequest : AccountTask
                where TResponse : Result
    {
        private const int MaintenanceMinutes = 30;

        public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken)
        {
            var accountId = request.AccountId;
            var cacheExecuteAt = request.ExecuteAt;
            var browser = chromeManager.Get(accountId);

            // the sleep task closes and opens the browser itself, the page does not matter to it
            if (request is not SleepTask.Task)
            {
                if (!browser.IsInitialized)
                {
                    var openResult = await openBrowserCommand.HandleAsync(new(browser), cancellationToken);
                    if (openResult.IsFailed) return (TResponse)openResult;
                }

                var state = await browser.CurrentPage.GetPageState();
                if (state == PageStateEnums.Unknown)
                {
                    // it may still be loading
                    await browser.Wait(browser.CurrentPage.GetServerTime());
                    state = await browser.CurrentPage.GetPageState();
                }
                request.ExecuteAt = cacheExecuteAt;

                switch (state)
                {
                    case PageStateEnums.Ingame:
                        await updateAccountInfoCommand.HandleAsync(new(browser), cancellationToken);
                        break;

                    case PageStateEnums.Login when request is LoginTask.Task:
                        break;

                    case PageStateEnums.Login:
                        taskManager.Add<LoginTask.Task>(new(accountId), first: true);
                        logger.Information("Account is logout. Re-login now");
                        return (TResponse)ReSchedule.Error(request.ExecuteAt.AddSeconds(1));

                    case PageStateEnums.Captcha:
                        return (TResponse)Hold.Error(HoldReasonEnums.Captcha);

                    case PageStateEnums.Banned:
                        return (TResponse)Hold.Error(HoldReasonEnums.Banned);

                    case PageStateEnums.Maintenance:
                        logger.Warning("The game is under maintenance. The browser will reopen in {Minutes} minutes", MaintenanceMinutes);
                        taskManager.Sleep(accountId, DateTime.Now.AddMinutes(MaintenanceMinutes));
                        return (TResponse)ReSchedule.Error(request.ExecuteAt);

                    default:
                        logger.Error("The page is neither the game nor the login form. Please check the browser at {Url}", browser.CurrentUrl);
                        return (TResponse)Stop.Error;
                }
            }

            var response = await Next(request, cancellationToken);
            if (!browser.IsInitialized || response.HasError<Hold>()) return response;

            var stateAfter = await browser.CurrentPage.GetPageState();
            if (stateAfter == PageStateEnums.Captcha) return (TResponse)Hold.Error(HoldReasonEnums.Captcha);
            if (stateAfter == PageStateEnums.Banned) return (TResponse)Hold.Error(HoldReasonEnums.Banned);
            if (stateAfter == PageStateEnums.Ingame)
            {
                await updateAccountInfoCommand.HandleAsync(new(browser), cancellationToken);
                await updateAdventureCommand.HandleAsync(new(browser), cancellationToken);
                await updateDailyQuestCommand.HandleAsync(new(browser), cancellationToken);
                await updateHeroLevelUpCommand.HandleAsync(new(browser), cancellationToken);
            }

            return response;
        }
    }
}