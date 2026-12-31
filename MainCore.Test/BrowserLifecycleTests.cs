using MainCore.Features.Sleep;
using MainCore.Infrasturecture;
using MainCore.Services;
using MainCore.Shared.Errors;

using Microsoft.EntityFrameworkCore;

namespace MainCore.Test;

public sealed class BrowserLifecycleTests
{
    [Fact]
    public async Task PausedSleep_ContinuesTheSameSleep()
    {
        using var host = new BotTestHost();
        var handler = host.Get<SleepTask.Handler>();
        var task = new SleepTask.Task(host.AccountId);

        using var firstPause = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var first = await handler.HandleAsync(task, firstPause.Token);
        first.HasError<Cancel>().ShouldBeTrue();
        var sleepEnd = task.SleepEnd.ShouldNotBeNull();
        sleepEnd.ShouldBeGreaterThan(DateTime.Now);

        using var secondPause = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var second = await handler.HandleAsync(task, secondPause.Token);
        second.HasError<Cancel>().ShouldBeTrue();
        task.SleepEnd.ShouldBe(sleepEnd);
    }

    [Fact]
    public void ChromeManager_TriesAgainAfterAFailedCreation()
    {
        using var host = new BotTestHost();
        var broken = true;
        var factory = Substitute.For<IDbContextFactory<AppDbContext>>();
        factory.CreateDbContext().Returns(_ => broken ? throw new InvalidOperationException("database is locked") : host.CreateContext());
        var manager = new ChromeManager(factory);

        Should.Throw<InvalidOperationException>(() => manager.Get(host.AccountId));
        broken = false;
        manager.Get(host.AccountId).AccountId.ShouldBe(host.AccountId);
    }
}
