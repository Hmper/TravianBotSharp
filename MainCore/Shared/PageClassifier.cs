using System.Text.RegularExpressions;

namespace MainCore.Shared;

public sealed record PageSnapshot
{
    public bool HasServerTime { get; init; }
    public bool HasStockBar { get; init; }
    public bool HasLoginButton { get; init; }
    public bool HasCaptcha { get; init; }
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";
}

/// <summary>
/// Tells what kind of page the browser shows. The wording of real captcha and ban pages is not documented,
/// so anything that is not recognised is Unknown and stops the account too.
/// </summary>
public static partial class PageClassifier
{
    // the text of players (messages, profiles, chat) also ends up in the page, so it is only read when the page is not a normal game page
    private const string _snapshotScript = @"() => {
        const isVisible = (el) => {
            const box = el.getBoundingClientRect();
            const style = window.getComputedStyle(el);
            return box.width > 20 && box.height > 20 && style.visibility !== 'hidden' && style.display !== 'none';
        };
        const captchas = document.querySelectorAll([
            'iframe[src*=""recaptcha""]',
            'iframe[src*=""hcaptcha""]',
            'iframe[src*=""challenges.cloudflare.com""]',
            '.g-recaptcha', '.h-captcha', '.cf-turnstile', '#captcha', '.captcha'
        ].join(','));
        return {
            HasServerTime: document.querySelector('#servertime') !== null,
            HasStockBar: document.querySelector('#stockBar') !== null,
            HasLoginButton: document.querySelector('#loginScene button.green') !== null,
            HasCaptcha: Array.from(captchas).some(el => isVisible(el) && el.closest('.grecaptcha-badge') === null),
            Title: document.title || '',
            Text: document.body ? document.body.innerText.slice(0, 20000) : ''
        };
    }";

    public static async Task<PageStateEnums> GetPageState(this IPage page)
    {
        try
        {
            var snapshot = await page.EvaluateAsync<PageSnapshot>(_snapshotScript);
            return Classify(snapshot);
        }
        catch (PlaywrightException)
        {
            // the page is navigating right now
            return PageStateEnums.Unknown;
        }
    }

    public static PageStateEnums Classify(PageSnapshot? snapshot)
    {
        if (snapshot is null) return PageStateEnums.Unknown;
        if (snapshot.HasCaptcha || ChallengeTitle().IsMatch(snapshot.Title)) return PageStateEnums.Captcha;
        if (snapshot.HasServerTime && snapshot.HasStockBar) return PageStateEnums.Ingame;
        if (BanNotice().IsMatch(snapshot.Text)) return PageStateEnums.Banned;
        if (snapshot.HasServerTime) return PageStateEnums.Ingame;
        if (snapshot.HasLoginButton) return PageStateEnums.Login;
        if (MaintenanceNotice().IsMatch(snapshot.Text)) return PageStateEnums.Maintenance;
        return PageStateEnums.Unknown;
    }

    /// <summary>Waits until the page is something other than a login form or a page that is still loading.</summary>
    public static async Task<PageStateEnums> WaitForLoginResult(this IPage page, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var end = DateTime.UtcNow + timeout;
        while (true)
        {
            var state = await page.GetPageState();
            if (state is not (PageStateEnums.Login or PageStateEnums.Unknown) || DateTime.UtcNow >= end) return state;
            await Task.Delay(500, cancellationToken);
        }
    }

    [GeneratedRegex(@"^\s*(just a moment|attention required|un momento|um momento|einen moment|un instant)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex ChallengeTitle();

    [GeneratedRegex(
        @"\b(account|avatar)\b.{0,40}\b(banned|suspended|blocked|locked|punished)\b" +
        @"|\bconta\b.{0,40}\b(banida|suspensa|bloqueada)\b" +
        @"|\b(account|konto)\b.{0,40}\b(gesperrt|suspendiert)\b" +
        @"|\bcuenta\b.{0,40}\b(baneada|suspendida|bloqueada)\b" +
        @"|\bcompte\b.{0,40}\b(banni|suspendu|bloqué)\b" +
        @"|\baccount\b.{0,40}\b(bannato|sospeso|bloccato)\b" +
        @"|\bkonto\b.{0,40}\b(zablokowane|zawieszone|zbanowane)\b" +
        @"|\bhesab\w*\b.{0,40}\b(yasakland\w*|askıya|engellen\w*)" +
        @"|\bаккаунт\w*\b.{0,40}\b(заблокирован|приостановлен|забанен)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, 1000)]
    private static partial Regex BanNotice();

    [GeneratedRegex(
        @"\bmaintenance\b|\bwartung(sarbeiten)?\b|\bmanutenção\b|\bmantenimiento\b|\bmanutenzione\b|\bkonserwac\w*|\bbakım\b|\bтехническ\w+ (работ|обслуж)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex MaintenanceNotice();
}
