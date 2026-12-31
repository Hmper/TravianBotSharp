using System.Collections.Concurrent;

using Serilog;

namespace MainCore.Services;

[RegisterSingleton<ChromeManager>]
public sealed class ChromeManager(IDbContextFactory<AppDbContext> contextFactory)
{
    private readonly ConcurrentDictionary<AccountId, Lazy<IChromeBrowser>> _dictionary = new();

    public IChromeBrowser Get(AccountId accountId)
    {
        var browser = _dictionary.GetOrAdd(
            accountId,
            id => new Lazy<IChromeBrowser>(() => CreateBrowser(id), LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return browser.Value;
        }
        catch
        {
            // Lazy keeps the exception, so without this every later call would fail with the same error
            _dictionary.TryRemove(new KeyValuePair<AccountId, Lazy<IChromeBrowser>>(accountId, browser));
            throw;
        }
    }

    private IChromeBrowser CreateBrowser(AccountId accountId)
    {
        var browser = new ChromeBrowser(contextFactory);
        browser.SetAccountId(accountId);
        var logger = Log
            .ForContext("Account", GetAccountData(accountId))
            .ForContext("AccountId", accountId);
        browser.Logger = logger;
        return browser;
    }

    private string GetAccountData(AccountId accountId)
    {
        using var context = contextFactory.CreateDbContext();
        return context.GetAccountData(accountId);
    }

    public async Task Shutdown()
    {
        foreach (var id in _dictionary.Keys)
        {
            if (_dictionary.Remove(id, out Lazy<IChromeBrowser>? browser))
            {
                if (browser.IsValueCreated) await browser.Value.Shutdown();
            }
        }
    }
}