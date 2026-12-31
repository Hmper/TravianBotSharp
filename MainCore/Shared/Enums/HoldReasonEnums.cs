namespace MainCore.Shared.Enums;

/// <summary>Why an account is held. A held account does nothing until the user releases it.</summary>
public enum HoldReasonEnums
{
    None,
    Captcha,
    Banned,
    LoginRejected,
    TooManyLogins,
    RepeatedFailures,
    RepeatedActions,
}

public static class HoldReasonExtension
{
    public static string GetMessage(this HoldReasonEnums reason) => reason switch
    {
        HoldReasonEnums.Captcha => "The game asks for a captcha. Solve it yourself in the browser.",
        HoldReasonEnums.Banned => "The game shows a ban or suspension notice. Read it in the browser.",
        HoldReasonEnums.LoginRejected => "The game did not accept the login. Check the username and the password.",
        HoldReasonEnums.TooManyLogins => "The game logged this account out too many times today.",
        HoldReasonEnums.RepeatedFailures => "Several actions failed in a short time. The game may have changed or the connection may be unstable.",
        HoldReasonEnums.RepeatedActions => "The same task kept running again and again without finishing.",
        _ => "",
    };
}
