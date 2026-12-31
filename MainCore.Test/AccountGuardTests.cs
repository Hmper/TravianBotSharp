using MainCore.Features.Login;
using MainCore.Features.Sleep;
using MainCore.Features.StartAdventure;
using MainCore.Infrasturecture.Entities;
using MainCore.Infrasturecture.Extensions;
using MainCore.Services;
using MainCore.Shared.Enums;

using Microsoft.Extensions.DependencyInjection;

namespace MainCore.Test;

public sealed class AccountGuardTests : IDisposable
{
    private static readonly DateTime Noon = new(2026, 5, 10, 12, 0, 0);

    private readonly BotTestHost _host = new();
    private AccountGuard Guard => _host.Get<AccountGuard>();

    public void Dispose() => _host.Dispose();

    private void Set(params (AccountSettingEnums Setting, int Value)[] settings)
    {
        using var context = _host.CreateContext();
        context.SaveAccountSetting(_host.AccountId, settings.ToDictionary(x => x.Setting, x => x.Value));
    }

    /// <summary>What a new start of the bot would see: same database, nothing in memory.</summary>
    private AccountGuard Restart()
    {
        return ActivatorUtilities.CreateInstance<AccountGuard>(_host.Get<IServiceProvider>());
    }

    [Fact]
    public void Usage_SurvivesARestartAndStartsAgainTheNextDay()
    {
        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(2), 40, Noon);
        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(1), 2, Noon);
        Guard.AddFarmRound(_host.AccountId, Noon);

        var usage = Restart().GetUsage(_host.AccountId, Noon);
        usage.Online.ShouldBe(TimeSpan.FromHours(3));
        usage.PageLoads.ShouldBe(42);
        usage.FarmRounds.ShouldBe(1);

        var tomorrow = Guard.GetUsage(_host.AccountId, Noon.AddDays(1));
        tomorrow.Online.ShouldBe(TimeSpan.Zero);
        tomorrow.PageLoads.ShouldBe(0);
        tomorrow.FarmRounds.ShouldBe(0);
    }

    [Fact]
    public void DailyLimit_RestsUntilTheNextMorning()
    {
        Set((AccountSettingEnums.MaxOnlineHours, 2), (AccountSettingEnums.NightRestStart, 23), (AccountSettingEnums.NightRestHours, 8));
        Guard.GetRestEnd(_host.AccountId, Noon).ShouldBeNull();

        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(2), 0, Noon);
        // midnight is inside the night rest, so the account continues when that one ends
        var end = Guard.GetRestEnd(_host.AccountId, Noon).ShouldNotBeNull();
        end.ShouldBeInRange(Noon.Date.AddDays(1).AddHours(7), Noon.Date.AddDays(1).AddHours(8));
        Restart().GetRestEnd(_host.AccountId, Noon).ShouldBe(end);
    }

    [Fact]
    public void DailyLimit_RestsUntilMidnightWithoutNightRest()
    {
        Set((AccountSettingEnums.MaxOnlineHours, 2), (AccountSettingEnums.NightRestHours, 0));
        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(2), 0, Noon);
        var end = Guard.GetRestEnd(_host.AccountId, Noon).ShouldNotBeNull();
        end.ShouldBeInRange(Noon.Date.AddDays(1), Noon.Date.AddDays(1).AddHours(1));
    }

    [Theory]
    [InlineData(22, false)]
    [InlineData(0, true)]
    [InlineData(6, true)]
    [InlineData(8, false)]
    [InlineData(15, false)]
    public void NightRest_CrossesMidnight(int hour, bool isResting)
    {
        Set((AccountSettingEnums.NightRestStart, 23), (AccountSettingEnums.NightRestHours, 8));
        var end = Guard.GetRestEnd(_host.AccountId, Noon.Date.AddHours(hour));
        end.HasValue.ShouldBe(isResting);
        if (isResting) end!.Value.ShouldBeInRange(Noon.Date.AddHours(7), Noon.Date.AddHours(8));
    }

    [Fact]
    public void StoredLimitsOutOfRange_AreClamped()
    {
        Set((AccountSettingEnums.MaxOnlineHours, 500), (AccountSettingEnums.NightRestHours, 0), (AccountSettingEnums.MaxFarmRounds, 5000));
        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(16), 0, Noon);
        Guard.GetRestEnd(_host.AccountId, Noon).ShouldNotBeNull();

        for (var i = 0; i < 100; i++) Guard.AddFarmRound(_host.AccountId, Noon);
        Guard.CanStartFarmRound(_host.AccountId, Noon).ShouldBeFalse();
    }

    [Fact]
    public void FarmRounds_StopAtTheDailyLimit()
    {
        Set((AccountSettingEnums.MaxFarmRounds, 2));
        Guard.AddFarmRound(_host.AccountId, Noon);
        Guard.CanStartFarmRound(_host.AccountId, Noon).ShouldBeTrue();
        Guard.AddFarmRound(_host.AccountId, Noon);
        Guard.CanStartFarmRound(_host.AccountId, Noon).ShouldBeFalse();
        Guard.CanStartFarmRound(_host.AccountId, Noon.AddDays(1)).ShouldBeTrue();
    }

    [Fact]
    public void Logins_AreLimitedPerDay()
    {
        for (var i = 0; i < AccountGuard.MaxLogins; i++) Guard.TryAddLogin(_host.AccountId, Noon).ShouldBeTrue();
        Guard.TryAddLogin(_host.AccountId, Noon).ShouldBeFalse();
        Restart().TryAddLogin(_host.AccountId, Noon).ShouldBeFalse();
        Guard.TryAddLogin(_host.AccountId, Noon.AddDays(1)).ShouldBeTrue();
    }

    [Fact]
    public void Failures_TripTheBreakerOnlyWhenCloseTogether()
    {
        Guard.AddFailure(_host.AccountId, Noon).ShouldBeFalse();
        Guard.AddFailure(_host.AccountId, Noon.AddMinutes(20)).ShouldBeFalse();
        Guard.AddFailure(_host.AccountId, Noon.AddMinutes(40)).ShouldBeFalse();
        Guard.AddFailure(new AccountId(2), Noon.AddMinutes(45)).ShouldBeFalse();
        Guard.AddFailure(_host.AccountId, Noon.AddMinutes(45)).ShouldBeTrue();
    }

    [Fact]
    public void RepeatedRuns_TripTheBreakerPerTask()
    {
        var task = new StartAdventureTask.Task(_host.AccountId);
        var other = new LoginTask.Task(_host.AccountId);
        for (var i = 1; i < AccountGuard.MaxRuns; i++) Guard.AddRun(_host.AccountId, task, Noon.AddSeconds(i)).ShouldBeFalse();
        Guard.AddRun(_host.AccountId, other, Noon.AddSeconds(40)).ShouldBeFalse();
        Guard.AddRun(_host.AccountId, task, Noon.AddSeconds(41)).ShouldBeTrue();
    }

    [Fact]
    public async Task Hold_SurvivesARestartAndStopsEveryTask()
    {
        Guard.Hold(_host.AccountId, HoldReasonEnums.Captcha);
        Restart().GetHold(_host.AccountId).ShouldBe(HoldReasonEnums.Captcha);

        var taskManager = _host.Get<TaskManager>();
        taskManager.Add(new StartAdventureTask.Task(_host.AccountId));
        taskManager.SetStatus(_host.AccountId, StatusEnums.Online);
        await _host.Get<TimerManager>().Execute(_host.AccountId);

        taskManager.GetStatus(_host.AccountId).ShouldBe(StatusEnums.Paused);
        _host.Get<ChromeManager>().Get(_host.AccountId).IsInitialized.ShouldBeFalse();

        Guard.Release(_host.AccountId);
        Guard.GetHold(_host.AccountId).ShouldBe(HoldReasonEnums.None);
    }

    [Fact]
    public async Task DueTask_DuringRestPutsTheAccountToSleepInstead()
    {
        Set((AccountSettingEnums.MaxOnlineHours, 1));
        Guard.AddActivity(_host.AccountId, TimeSpan.FromHours(1), 0, DateTime.Now);

        var taskManager = _host.Get<TaskManager>();
        taskManager.Add(new StartAdventureTask.Task(_host.AccountId));
        taskManager.SetStatus(_host.AccountId, StatusEnums.Online);
        await _host.Get<TimerManager>().Execute(_host.AccountId);

        var tasks = taskManager.GetTaskList(_host.AccountId);
        tasks.OfType<SleepTask.Task>().Single().SleepEnd.ShouldNotBeNull().ShouldBeGreaterThan(DateTime.Now);
        tasks.OfType<StartAdventureTask.Task>().Count().ShouldBe(1);
        _host.Get<ChromeManager>().Get(_host.AccountId).IsInitialized.ShouldBeFalse();
    }

    [Fact]
    public void OverdueTasks_GetSeparateTimes()
    {
        var taskManager = _host.Get<TaskManager>();
        taskManager.Add(new StartAdventureTask.Task(_host.AccountId) { ExecuteAt = DateTime.Now.AddHours(-3) });
        taskManager.Add(new MainCore.Features.StartFarmList.StartFarmListTask.Task(_host.AccountId) { ExecuteAt = DateTime.Now.AddHours(-2) });
        taskManager.Add(new MainCore.Features.ClaimDailyQuest.ClaimDailyQuestTask.Task(_host.AccountId) { ExecuteAt = DateTime.Now.AddHours(-1) });
        var before = DateTime.Now;

        taskManager.SpreadOverdue(_host.AccountId);

        var times = taskManager.GetTaskList(_host.AccountId).Select(x => x.ExecuteAt).Order().ToList();
        times[0].ShouldBeLessThan(before);
        (times[1] - before).TotalSeconds.ShouldBeInRange(30, 125);
        (times[2] - times[1]).TotalSeconds.ShouldBeInRange(30, 120);
    }
}
