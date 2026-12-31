namespace MainCore.Features.Login;

[Handler]
public static partial class LoginCommand
{
    public sealed record Command(IChromeBrowser Browser, string Username, string Password) : ICommand
    {
        public string Name => nameof(LoginCommand).Humanize();

        /// <summary>How long to wait for the answer after sending the credentials.</summary>
        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    }

    private static async ValueTask<Result> HandleAsync(Command command, CancellationToken cancellationToken)
    {
        var (browser, username, password) = command;

        var page = browser.CurrentPage;
        if (await page.IsIngamePage()) return Result.Ok();

        Result result;

        result = await browser.Input(page.GetUsernameInput(), username);
        if (result.IsFailed) return result;

        result = await browser.Input(page.GetPasswordInput(), password);
        if (result.IsFailed) return result;

        result = await browser.Click(page.GetLoginButton());
        if (result.IsFailed) return result;

        // the credentials are out now, so a page that is still the login form means they were refused
        return await page.WaitForLoginResult(command.Timeout, cancellationToken) switch
        {
            PageStateEnums.Ingame => Result.Ok(),
            PageStateEnums.Captcha => Hold.Error(HoldReasonEnums.Captcha),
            PageStateEnums.Banned => Hold.Error(HoldReasonEnums.Banned),
            PageStateEnums.Login => Hold.Error(HoldReasonEnums.LoginRejected),
            _ => Retry.Error,
        };
    }
}