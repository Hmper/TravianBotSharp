namespace MainCore.Shared.Enums
{
    public enum AccountSettingEnums
    {
        ClickDelayMin = 1,
        ClickDelayMax,
        TaskDelayMin,
        TaskDelayMax,
        EnableAutoLoadVillageBuilding,
        UseStartAllButton,
        FarmIntervalMin,
        FarmIntervalMax,
        Tribe,
        WorkTimeMin,
        WorkTimeMax,
        SleepTimeMin,
        SleepTimeMax,
        HeadlessChrome,
        EnableAutoStartAdventure,
        EnableAutoClaimDailyQuest,
        EnableAutoSetHeroPoint,
        MaxOnlineHours,
        NightRestStart,
        NightRestHours,
        MaxFarmRounds,

        // written by the bot itself, never shown, imported or exported
        HoldReason = 1000,
        UsageDay,
        UsageOnlineSeconds,
        UsagePageLoads,
        UsageFarmRounds,
        UsageLogins,
    }

    public static class AccountSettingExtension
    {
        public static bool IsInternal(this AccountSettingEnums setting) => setting >= AccountSettingEnums.HoldReason;
    }
}