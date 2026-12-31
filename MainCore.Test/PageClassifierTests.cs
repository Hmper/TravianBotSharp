using MainCore.Features.Login;
using MainCore.Services;
using MainCore.Shared;
using MainCore.Shared.Enums;
using MainCore.Shared.Errors;
using MainCore.Test.Parsers;

using Microsoft.Playwright;

namespace MainCore.Test;

public sealed class PageClassifierTests(PlaywrightFixture fixture) : ParserTestBase(fixture)
{
    private const string Ingame = "<div id='servertime'>12:00</div><div id='stockBar'>1</div>";
    private const string LoginForm = "<div id='loginScene'><input name='name'><input name='password'><button class='green' type='button'>Login</button></div>";
    private const string Box = "style='display:block;width:300px;height:80px'";

    [Theory]
    [InlineData("Your account has been suspended")]
    [InlineData("This avatar was banned")]
    [InlineData("A sua conta foi suspensa")]
    [InlineData("Dein Account wurde gesperrt")]
    [InlineData("Tu cuenta ha sido bloqueada")]
    [InlineData("Votre compte est suspendu")]
    [InlineData("Il tuo account è stato sospeso")]
    [InlineData("Twoje konto zostało zablokowane")]
    [InlineData("Hesabınız askıya alındı")]
    [InlineData("Ваш аккаунт заблокирован")]
    public void BanNotice_IsRecognised(string text)
    {
        PageClassifier.Classify(new() { Text = text }).ShouldBe(PageStateEnums.Banned);
        PageClassifier.Classify(new() { Text = text, HasServerTime = true }).ShouldBe(PageStateEnums.Banned);
        PageClassifier.Classify(new() { Text = text, HasLoginButton = true }).ShouldBe(PageStateEnums.Banned);
    }

    [Fact]
    public void PlayerTextOnAGamePage_IsNotABanNotice()
    {
        PageClassifier.Classify(new() { HasServerTime = true, HasStockBar = true, Text = "my account was banned last year, maintenance" })
            .ShouldBe(PageStateEnums.Ingame);
    }

    [Theory]
    [InlineData("The server is down for maintenance", PageStateEnums.Maintenance)]
    [InlineData("Servidor em manutenção", PageStateEnums.Maintenance)]
    [InlineData("Ведутся технические работы", PageStateEnums.Maintenance)]
    [InlineData("404 not found", PageStateEnums.Unknown)]
    [InlineData("", PageStateEnums.Unknown)]
    public void PagesOutsideTheGame(string text, PageStateEnums expected)
    {
        PageClassifier.Classify(new() { Text = text }).ShouldBe(expected);
        PageClassifier.Classify(null).ShouldBe(PageStateEnums.Unknown);
    }

    [Theory]
    [InlineData(Ingame, PageStateEnums.Ingame)]
    [InlineData(LoginForm, PageStateEnums.Login)]
    [InlineData(LoginForm + "<div class='g-recaptcha' " + Box + "></div>", PageStateEnums.Captcha)]
    [InlineData(Ingame + "<div class='h-captcha' " + Box + "></div>", PageStateEnums.Captcha)]
    // the badge of the invisible captcha is always there and asks for nothing
    [InlineData(LoginForm + "<div class='grecaptcha-badge' " + Box + "><iframe src='about:blank?recaptcha' " + Box + "></iframe></div>", PageStateEnums.Login)]
    [InlineData(Ingame + "<div class='g-recaptcha' style='display:none;width:300px;height:80px'></div>", PageStateEnums.Ingame)]
    [InlineData("<title>Just a moment...</title><p>Checking your browser</p>", PageStateEnums.Captcha)]
    [InlineData("<p>Your account has been banned.</p>", PageStateEnums.Banned)]
    [InlineData("<p>Scheduled maintenance</p>", PageStateEnums.Maintenance)]
    [InlineData("<p>hello</p>", PageStateEnums.Unknown)]
    public async Task RealPages(string html, PageStateEnums expected)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(html);
        (await page.GetPageState()).ShouldBe(expected);
    }

    [Theory]
    [InlineData("", HoldReasonEnums.LoginRejected)]
    [InlineData("<div class='g-recaptcha' " + Box + "></div>", HoldReasonEnums.Captcha)]
    [InlineData("<p>This account is suspended.</p>", HoldReasonEnums.Banned)]
    public async Task RefusedLogin_HoldsAndSendsTheCredentialsOnce(string answer, HoldReasonEnums reason)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(LoginForm + "<div id='answer'></div>");
        var (browser, clicks) = CreateBrowser(page, () => page.EvaluateAsync("x => document.querySelector('#answer').innerHTML = x", answer));

        using var host = new BotTestHost();
        var result = await host.Get<LoginCommand.Handler>().HandleAsync(
            new(browser, "player", "secret") { Timeout = TimeSpan.FromSeconds(1) }, CancellationToken.None);

        result.Errors.OfType<Hold>().Single().Reason.ShouldBe(reason);
        clicks().ShouldBe(1);
    }

    [Fact]
    public async Task AcceptedLogin_Succeeds()
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(LoginForm);
        var (browser, _) = CreateBrowser(page, () => page.EvaluateAsync("x => setTimeout(() => document.body.innerHTML = x, 300)", Ingame));

        using var host = new BotTestHost();
        var result = await host.Get<LoginCommand.Handler>().HandleAsync(new(browser, "player", "secret"), CancellationToken.None);
        result.IsSuccess.ShouldBeTrue();
    }

    private static (IChromeBrowser Browser, Func<int> Clicks) CreateBrowser(IPage page, Func<Task> onClick)
    {
        var clicks = 0;
        var browser = Substitute.For<IChromeBrowser>();
        browser.CurrentPage.Returns(page);
        browser.Input(Arg.Any<ILocator>(), Arg.Any<string>(), Arg.Any<string?>()).Returns(FluentResults.Result.Ok());
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(async _ =>
        {
            clicks++;
            await onClick();
            return FluentResults.Result.Ok();
        });
        return (browser, () => clicks);
    }
}
