namespace IdentityApi.Endpoints.Account;

/// <summary>
/// Shared configuration and host-URL checks for the OpenID Connect interaction steps (<c>/api/account/*</c>).
/// </summary>
public sealed class IdentityAccountGroup : Group
{
    public IdentityAccountGroup()
    {
        Configure("", endpoint =>
        {
            endpoint.AllowAnonymous();
            endpoint.Description(x => x.WithTags("Account"));
        });
    }

    internal static string? LocalPathForCurrentHost(HttpContext httpContext, string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal))
            return url;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http"))
            return null;

        var requestHost = httpContext.Request.Host;
        var uriHost = HostString.FromUriComponent(uri);
        if (!string.Equals(uriHost.Host, requestHost.Host, StringComparison.OrdinalIgnoreCase))
            return null;

        var portMatches = requestHost.Port is { } port ? port == uri.Port : uri.IsDefaultPort;
        return portMatches ? uri.PathAndQuery : null;
    }
}
