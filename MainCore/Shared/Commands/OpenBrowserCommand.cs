namespace MainCore.Shared.Commands;

[Handler]
public sealed partial class OpenBrowserCommand(
    IDbContextFactory<AppDbContext> contextFactory,
    ILogger logger)
{
    public sealed record Command(IChromeBrowser Browser) : IBrowserCommand
    {
        public string Name => $"{nameof(OpenBrowserCommand)}";
    }

    private async ValueTask<Result> HandleAsync(Command command)
    {
        var browser = command.Browser;
        var accountId = browser.AccountId;

        var access = GetAccess(accountId);
        if (access is null)
        {
            logger.Error("Account has no access to log in with");
            return Stop.Error;
        }
        logger.Information("Using connection {Proxy} to start chrome", access);

        var (username, server, headless) = GetAccount(accountId);
        var chromeSetting = new ChromeSetting()
        {
            ProfilePath = GetProfilePath(server, username),
            UserAgent = access.UserAgent,
            ProxyHost = access.ProxyHost,
            ProxyPort = access.ProxyPort,
            ProxyUsername = access.ProxyUsername,
            ProxyPassword = access.ProxyPassword,
            IsHeadless = headless,
        };

        try
        {
            await browser.Setup(chromeSetting);
            var navigateResult = await browser.Navigate(server);
            if (navigateResult.IsFailed)
            {
                await browser.Shutdown();
                return navigateResult.WithError($"Cannot open {server} using connection {access}");
            }
        }
        catch
        {
            // a half opened browser keeps the profile locked, so the next attempt would fail as well
            await browser.Shutdown();
            throw;
        }

        UpdateLastUsed(access);
        return Result.Ok();
    }

    private static string GetProfilePath(string server, string username)
    {
        var uri = new Uri(server);
        var serverFolderName = uri.Host.Replace(".", "_");
        return Path.Combine(serverFolderName, username);
    }

    private (string Username, string Server, bool headless) GetAccount(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        var account = context.Accounts
           .Where(x => x.Id == accountId.Value)
           .Select(x => new
           {
               x.Username,
               x.Server
           })
           .First();

        var headless = context.BooleanByName(accountId, AccountSettingEnums.HeadlessChrome);
        return (account.Username, account.Server, headless);
    }

    private void UpdateLastUsed(AccessDto access)
    {
        using var context = contextFactory.CreateDbContext();
        context.Accesses
           .Where(x => x.Id == access.Id.Value)
           .ExecuteUpdate(x => x.SetProperty(x => x.LastUsed, x => DateTime.Now));
    }

    /// <summary>
    /// Always the same access: the one used last, or the first one of a new account.
    /// Moving to another connection is a decision for the user, so a broken one stops the account instead.
    /// </summary>
    private AccessDto? GetAccess(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        return context.Accesses
          .Where(x => x.AccountId == accountId.Value)
          .OrderByDescending(x => x.LastUsed)
          .ThenBy(x => x.Id)
          .Select(x => new AccessDto
          {
              Id = new AccessId(x.Id),
              Username = x.Username,
              Password = x.Password,
              ProxyHost = x.ProxyHost,
              ProxyPort = x.ProxyPort,
              ProxyUsername = x.ProxyUsername,
              ProxyPassword = x.ProxyPassword,
              UserAgent = x.Useragent,
              LastUsed = x.LastUsed
          })
          .FirstOrDefault();
    }
}
