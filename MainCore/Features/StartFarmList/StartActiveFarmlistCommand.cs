namespace MainCore.Features.StartFarmList;

[Handler]
public static partial class StartActiveFarmlistCommand
{
    public sealed record Command(IChromeBrowser Browser, List<FarmId> Farms, HashSet<FarmId> SentFarms) : ICommand
    {
        public string Name => nameof(StartActiveFarmlistCommand).Humanize();
    }

    private static async ValueTask<Result> HandleAsync(Command command)
    {
        var (browser, farmLists, sentFarms) = command;

        Result result;
        foreach (var farmList in farmLists.Where(x => !sentFarms.Contains(x)))
        {
            result = await browser.Click(browser.CurrentPage.GetStartButton(farmList));
            if (result.IsFailed) return result;
            sentFarms.Add(farmList);
        }
        return Result.Ok();
    }
}