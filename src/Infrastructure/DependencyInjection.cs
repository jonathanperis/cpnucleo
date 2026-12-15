using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Infrastructure;

public static class DependencyInjection
{
    private static readonly System.Net.IPNetwork[] DefaultTrustedProxyNetworks =
    [
        System.Net.IPNetwork.Parse("127.0.0.0/8"),
        System.Net.IPNetwork.Parse("::1/128")
    ];

    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("database", tags: ["ready"]);
        // WebApi traffic crosses Traefik and then the internal NGINX proxy; hosts routed by Traefik
        // alone override ForwardLimit to 1. PostConfigure runs after ASPNETCORE_FORWARDEDHEADERS_ENABLED's
        // Configure<ForwardedHeadersOptions> callback so untrusted private networks cannot spoof
        // X-Forwarded-For unless explicitly listed in ForwardedHeaders:KnownNetworks.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardLimit = 2;
        });
        services.PostConfigure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in ResolveTrustedNetworks(configuration))
            {
                options.KnownIPNetworks.Add(network);
            }
        });

        // Caller identity and access rules shared by both transports. Hosts that act on behalf of
        // the system (IdentityApi) register their own ICurrentUser before calling this method.
        services.AddHttpContextAccessor();
        services.TryAddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAccessGuard, AccessGuard>();
        services.AddScoped<AccessGuardInterceptor>();
        services.AddMemoryCache();
        services.AddSingleton<TokenSessionValidator>();

        services.AddSingleton(_ => NpgsqlDataSource.Create(
            configuration.GetValue<string>("DB_CONNECTION_STRING")
            ?? throw new InvalidOperationException("DB_CONNECTION_STRING configuration is missing.")));

        // EF Core — reuse the singleton NpgsqlDataSource pool instead of opening a second string-keyed pool.
        services.AddScoped<IApplicationDbContext>(provider => new ApplicationDbContext(
            provider.GetRequiredService<NpgsqlDataSource>(),
            provider.GetRequiredService<AccessGuardInterceptor>(),
            provider.GetRequiredService<ICurrentUser>()));
        services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();

        // Dapper Repository Basic
        services.AddScoped(provider => provider.GetRequiredService<NpgsqlDataSource>().CreateConnection());
        services.AddScoped<IProjectRepository, ProjectRepository>();

        services.AddScoped<IProjectCreateStore, ProjectCreateStore>();
        services.AddScoped<AccountStore>();

        // Dapper Repository Advanced
        services.AddScoped(provider => new UnitOfWork(
            provider.GetRequiredService<NpgsqlDataSource>().CreateConnection(),
            provider.GetRequiredService<ICurrentUser>(),
            provider.GetRequiredService<IAccessGuard>()));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<UnitOfWork>());
    }

    public static void UseInfrastructure(this IApplicationBuilder app)
    {
        app.UseDelta(
            getConnection: httpContext => httpContext.RequestServices.GetRequiredService<NpgsqlConnection>(),
            // Responses are filtered per caller, so validators must be too: otherwise a browser shared
            // by two accounts could revalidate one account's cached list for the other.
            suffix: httpContext => httpContext.User.FindFirst(CpnucleoClaimTypes.Subject)?.Value
                + "|" + httpContext.User.FindFirst(CpnucleoClaimTypes.Admin)?.Value
                + "|" + httpContext.User.FindFirst(CpnucleoClaimTypes.SecurityStamp)?.Value,
            // Only signed-in callers have cached data (and a suffix): anonymous requests (Swagger, "/")
            // would otherwise fail inside Delta. Live listing streams outlive any single snapshot;
            // ETags only make sense for plain GETs.
            shouldExecute: httpContext => httpContext.User.Identity?.IsAuthenticated == true
                && !httpContext.Request.Headers.Accept.Any(value =>
                    value?.Contains("text/event-stream", StringComparison.OrdinalIgnoreCase) == true));
    }

    private static IReadOnlyList<System.Net.IPNetwork> ResolveTrustedNetworks(IConfiguration configuration)
    {
        var configured = configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>();
        if (configured is { Length: > 0 })
        {
            return configured.Where(static x => !string.IsNullOrWhiteSpace(x))
                .Select(static x => System.Net.IPNetwork.Parse(x.Trim()))
                .ToArray();
        }

        var raw = configuration["ForwardedHeaders:KnownNetworks"];
        if (!string.IsNullOrWhiteSpace(raw))
        {
            return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(System.Net.IPNetwork.Parse)
                .ToArray();
        }

        return DefaultTrustedProxyNetworks;
    }
}
