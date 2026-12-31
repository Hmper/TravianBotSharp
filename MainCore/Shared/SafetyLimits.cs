namespace MainCore.Shared;

/// <summary>
/// Bounds for how active an account can be. The warning values are a cautious judgement,
/// the game does not publish any limit and staying below them does not prevent a ban.
/// </summary>
public static class SafetyLimits
{
    public const int MaxOnlineHours = 16;
    public const int WarnOnlineHours = 10;

    public const int MinSessionMinutes = 15;
    public const int WarnSessionMinutes = 5 * 60;
    public const int MinBreakMinutes = 15;
    public const int WarnBreakMinutes = 60;

    public const int MaxNightRestHours = 12;
    public const int WarnNightRestHours = 6;

    public const int MinFarmIntervalSeconds = 5 * 60;
    public const int WarnFarmIntervalSeconds = 30 * 60;
    public const int MaxFarmRounds = 100;
    public const int WarnFarmRounds = 30;

    public const int MinRepeatMinutes = 5;

    public static List<string> GetWarnings(IReadOnlyDictionary<AccountSettingEnums, int> settings)
    {
        var warnings = new List<string>();

        void Check(AccountSettingEnums setting, Func<int, bool> isRisky, Func<int, string> message)
        {
            if (settings.TryGetValue(setting, out var value) && isRisky(value)) warnings.Add(message(value));
        }

        Check(AccountSettingEnums.MaxOnlineHours, x => x > WarnOnlineHours, x => $"{x} hours online per day (more than {WarnOnlineHours}).");
        Check(AccountSettingEnums.WorkTimeMax, x => x > WarnSessionMinutes, x => $"Work time up to {x} minutes without a break (more than {WarnSessionMinutes}).");
        Check(AccountSettingEnums.SleepTimeMin, x => x < WarnBreakMinutes, x => $"Sleep time from only {x} minutes (less than {WarnBreakMinutes}).");
        Check(AccountSettingEnums.NightRestHours, x => x < WarnNightRestHours, x => x == 0 ? "No night rest." : $"Night rest of only {x} hours (less than {WarnNightRestHours}).");
        Check(AccountSettingEnums.FarmIntervalMin, x => x < WarnFarmIntervalSeconds, x => $"Farm interval from only {x} seconds (less than {WarnFarmIntervalSeconds}).");
        Check(AccountSettingEnums.MaxFarmRounds, x => x > WarnFarmRounds, x => $"{x} farm rounds per day (more than {WarnFarmRounds}).");
        return warnings;
    }
}
