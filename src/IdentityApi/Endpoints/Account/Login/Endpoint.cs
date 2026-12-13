using Microsoft.AspNetCore.Authentication;
using Open.IdentityServer;
using Open.IdentityServer.Extensions;
using Open.IdentityServer.Services;

namespace IdentityApi.Endpoints.Account.Login;

/// <summary>
/// Completes the sign-in step of the authorization code flow. The WebClient's Astro page posts the
/// form here (a real browser form post, so the identity cookie is first-party on this host); on
/// success the browser returns to the pending authorization request, which issues the code. Errors
/// go back to the Astro page with an error code. Passwords are checked timing-safely, failures lock
/// the login, and attempts are concurrency-capped; login names are never logged.
/// </summary>
public class Endpoint(
    IApplicationDbContext dbContext,
    TimingSafePasswordCheck passwordCheck,
    LoginThrottle throttle,
    IIdentityServerInteractionService interaction,
    IdentitySessions sessions,
    IConfiguration configuration,
    TimeProvider timeProvider) : Endpoint<Request>
{
    public const string ConcurrencyPolicy = "login-concurrency";

    public override void Configure()
    {
        Post("/account/login");
        Group<IdentityAccountGroup>();
        AllowFormData(urlEncoded: true);
        Description(x => x
            .ClearDefaultProduces(204)
            .Produces(302)
            .Produces<ApiErrorResponse>(403, "application/json")
            .Produces<ApiErrorResponse>(429, "application/json"));
        // Each attempt costs an Argon2id hash (64 MiB); cap how many run at once.
        Options(x => x.RequireRateLimiting(ConcurrencyPolicy));

        Summary(s =>
        {
            s.Summary = "Sign in for a pending authorization request";
            s.Description = "Form post from the WebClient sign-in page. Redirects to the authorization request on success, or back to the sign-in page with an error code.";
            s.Responses[302] = "Redirects to the pending authorization request on success, or back to the WebClient sign-in page with an error query parameter.";
            s.Responses[403] = "The form submission did not originate from a configured WebClient origin.";
            s.Responses[429] = "Too many concurrent or recent requests.";
        });
    }

    public override async Task HandleAsync(Request req, CancellationToken cancellationToken)
    {
        // Login CSRF defense: only the WebClient's own sign-in page may submit credentials.
        if (!SubmittedFromWebClient())
        {
            await Send.ForbiddenEnvelopeAsync("Sign-in must be submitted from the Cpnucleo sign-in page.", cancellationToken);
            return;
        }

        var rawAuthRequest = req.AuthRequest ?? string.Empty;
        var returnUrl = IdentityAccountGroup.LocalPathForCurrentHost(HttpContext, rawAuthRequest);
        if (returnUrl is null || !interaction.IsValidReturnUrl(returnUrl))
        {
            await BackToSignInAsync(rawAuthRequest, "request", authRequest: null);
            return;
        }

        var loginInput = req.Login ?? string.Empty;
        var passwordInput = req.Password ?? string.Empty;
        // Login names are personal data (and sometimes mistyped passwords): they are never logged.
        var normalizedLogin = loginInput.Trim().ToLowerInvariant();
        // Bounded before hashing so oversized inputs can't inflate Argon2 work.
        if (normalizedLogin.Length == 0 || loginInput.Length > Domain.Common.Guard.LoginMaxLength ||
            passwordInput.Length == 0 || passwordInput.Length > PasswordPolicy.MaximumLength)
        {
            await BackToSignInAsync(rawAuthRequest, "invalid");
            return;
        }

        if (throttle.RetryAfter(normalizedLogin) is { } retryAfter)
        {
            Logger.LogWarning("Sign-in rejected: too many failed attempts for this login.");
            await BackToSignInAsync(rawAuthRequest, "locked", Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)));
            return;
        }

        var matches = await dbContext.Users
            .Where(u => u.Login != null && u.Login.Trim().ToLower() == normalizedLogin)
            .Take(2).ToListAsync(cancellationToken);
        // Ambiguous legacy logins never authenticate an arbitrary account.
        var item = matches.Count == 1 ? matches[0] : null;

        // Always verify (against a dummy hash when there's no single match) so timing is uniform.
        var verified = passwordCheck.Verify(passwordInput, item?.Password);
        if (item is null || !verified)
        {
            throttle.RecordFailure(normalizedLogin);
            Logger.LogWarning("Sign-in failed: unknown, ambiguous or wrong credentials.");
            await BackToSignInAsync(rawAuthRequest, "invalid");
            return;
        }

        throttle.RecordSuccess(normalizedLogin);

        var now = timeProvider.GetUtcNow();
        var user = new IdentityServerUser(item.Id.ToString())
        {
            DisplayName = item.Login,
            AuthenticationTime = now.UtcDateTime,
            IdentityProvider = IdentityServerConstants.LocalIdentityProvider,
            AuthenticationMethods = { OidcConstants.AuthenticationMethods.Password },
            // The stamp at sign-in: a later password or login change ends this session.
            AdditionalClaims = { new Claim(CpnucleoClaimTypes.SecurityStamp, SecurityStamp.Compute(item)) }
        };
        // Absolute eight-hour session: the cookie never slides past the original sign-in.
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = false,
            IssuedUtc = now,
            ExpiresUtc = now + OidcSettings.MaximumSessionLength
        };
        await HttpContext.SignInAsync(user, properties);
        try
        {
            await sessions.StartAsync(properties.GetSessionId(), item.Id, cancellationToken);
        }
        catch
        {
            await HttpContext.SignOutAsync();
            throw;
        }

        Logger.LogInformation("Signed in user {UserId}.", item.Id);
        await Send.RedirectAsync(returnUrl, isPermanent: false, allowRemoteRedirects: false);
    }

    private bool SubmittedFromWebClient() =>
        OidcSettings.WebClientOrigins(configuration).Contains(SubmittingOrigin(), StringComparer.OrdinalIgnoreCase);

    private string SubmittingOrigin()
    {
        var origin = HttpContext.Request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(origin) && Uri.TryCreate(HttpContext.Request.Headers.Referer.ToString(), UriKind.Absolute, out var referer))
            origin = referer.GetLeftPart(UriPartial.Authority);
        return origin;
    }

    private Task BackToSignInAsync(string rawAuthRequest, string error, int? retryAfterSeconds = null) =>
        BackToSignInAsync(rawAuthRequest, error, rawAuthRequest, retryAfterSeconds);

    private Task BackToSignInAsync(string rawAuthRequest, string error, string? authRequest, int? retryAfterSeconds = null)
    {
        var query = new Dictionary<string, string?> { ["error"] = error };
        if (!string.IsNullOrWhiteSpace(authRequest)) query["authRequest"] = authRequest;
        if (retryAfterSeconds is { } seconds) query["retryAfter"] = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        // Back to the sign-in page the form came from (a configured WebClient origin).
        var url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(OidcSettings.LoginPageUrl(configuration, SubmittingOrigin()), query);
        return Send.RedirectAsync(url, isPermanent: false, allowRemoteRedirects: true);
    }
}
