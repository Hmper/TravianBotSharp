using FluentResults;

using MainCore.Features.StartFarmList;
using MainCore.Infrasturecture.Entities;
using MainCore.Services;
using MainCore.Shared.Errors;

using Microsoft.Playwright;

namespace MainCore.Test;

public sealed class FarmRoundTests
{
    [Fact]
    public async Task Retry_SendsOnlyTheListsThatAreMissing()
    {
        var page = Substitute.For<IPage>();
        List<FarmId> farms = [new(1), new(2), new(3)];
        var buttons = farms.ToDictionary(x => x, _ => Substitute.For<ILocator>());
        foreach (var (farm, button) in buttons)
        {
            page.Locator(Arg.Is<string>(x => x.Contains($"'{farm.Value}'")), Arg.Any<PageLocatorOptions?>()).Returns(button);
        }

        var clicks = new List<FarmId>();
        var failures = 1;
        var browser = Substitute.For<IChromeBrowser>();
        browser.CurrentPage.Returns(page);
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(call =>
        {
            var farm = buttons.Single(x => ReferenceEquals(x.Value, call.Arg<ILocator>())).Key;
            if (farm == new FarmId(2) && failures-- > 0) return Retry.Error;
            clicks.Add(farm);
            return Result.Ok();
        });

        using var host = new BotTestHost();
        var handler = host.Get<StartActiveFarmlistCommand.Handler>();
        HashSet<FarmId> sent = [];

        (await handler.HandleAsync(new(browser, farms, sent), CancellationToken.None)).HasError<Retry>().ShouldBeTrue();
        sent.ShouldBe([new FarmId(1)]);

        (await handler.HandleAsync(new(browser, farms, sent), CancellationToken.None)).IsSuccess.ShouldBeTrue();
        clicks.ShouldBe(farms);
    }
}
