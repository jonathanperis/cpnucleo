using System.Reflection;
using System.Xml.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Architecture.Tests;

public class FastEndpointsConfigurationTests
{
    private static readonly string[] HttpVerbRouteMethods = ["Get", "Post", "Put", "Delete", "Patch"];
    private static readonly string[] AuthenticationPackageNames = ["FastEndpoints.Security", "Microsoft.AspNetCore.Authentication.JwtBearer"];
    // The validation parameters themselves are covered behaviorally (Security.Unit.Tests and the
    // integration suite); this only pins that both API hosts use the shared configuration.
    private static readonly string[] JwtValidationSnippets =
    [
        "AddAuthentication(JwtBearerDefaults.AuthenticationScheme)",
        "options.MapInboundClaims = false",
        "options.MetadataAddress = JwtKeys.MetadataAddress(builder.Configuration)",
        "TokenValidationParameters = JwtKeys.ValidationParameters(builder.Configuration)",
        "OnTokenValidated",
        "GetRequiredService<TokenSessionValidator>()"
    ];

    [Fact]
    public void FastEndpointsPackageVersions_ShouldBeAligned()
    {
        // Versions are managed centrally; projects must not pin their own.
        var repositoryRoot = RepoPaths.Root;
        var pinnedInProjects = Directory
            .EnumerateFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(path => IsSourceProject(repositoryRoot, path))
            .SelectMany(projectPath => XDocument.Load(projectPath).Descendants("PackageReference")
                .Where(x => x.Attribute("Version") is not null)
                .Select(x => $"{Path.GetRelativePath(repositoryRoot, projectPath)}: {x.Attribute("Include")?.Value}"))
            .ToArray();
        pinnedInProjects.Should().BeEmpty("package versions belong in Directory.Packages.props");

        var fastEndpointsVersions = XDocument.Load(RepoPaths.Path("src/Directory.Packages.props"))
            .Descendants("PackageVersion")
            .Concat(XDocument.Load(RepoPaths.Path("Directory.Packages.props")).Descendants("PackageVersion"))
            .Where(x => x.Attribute("Include")?.Value.StartsWith("FastEndpoints", StringComparison.Ordinal) == true)
            .Select(x => x.Attribute("Version")?.Value)
            .ToArray();

        fastEndpointsVersions.Should().NotBeEmpty();
        fastEndpointsVersions.Distinct().Should().ContainSingle("all FastEndpoints packages should use the same reviewed version")
            .Which.Should().Be("9.0.0");
    }

    [Fact]
    public void AuthenticationPackages_ShouldStayInIdentityAndApiHosts()
    {
        var repositoryRoot = RepoPaths.Root;
        var projectsWithAuthenticationPackages = Directory
            .EnumerateFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(path => IsSourceProject(repositoryRoot, path))
            .SelectMany(projectPath => XDocument
                .Load(projectPath)
                .Descendants("PackageReference")
                .Where(x => AuthenticationPackageNames.Contains(x.Attribute("Include")?.Value, StringComparer.Ordinal))
                .Select(x => Path.GetRelativePath(repositoryRoot, projectPath)))
            .Distinct()
            .ToArray();

        projectsWithAuthenticationPackages.Should().BeEquivalentTo(
        [
            "src/GrpcServer/GrpcServer.csproj",
            "src/WebApi/WebApi.csproj"
        ], "API hosts validate bearer tokens; IdentityApi issues them as an OpenID Connect server");

        var projectsWithIdentityServer = Directory
            .EnumerateFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(path => IsSourceProject(repositoryRoot, path))
            .Where(projectPath => XDocument.Load(projectPath).Descendants("PackageReference")
                .Any(x => x.Attribute("Include")?.Value == "Open.IdentityServer"))
            .Select(projectPath => Path.GetRelativePath(repositoryRoot, projectPath))
            .ToArray();
        projectsWithIdentityServer.Should().BeEquivalentTo(["src/IdentityApi/IdentityApi.csproj"]);
    }

    [Theory]
    [InlineData("src/WebApi/Program.cs")]
    [InlineData("src/GrpcServer/Program.cs")]
    public void ApiHosts_ShouldValidateIdentityApiBearerTokens(string programPath)
    {
        var program = RepoPaths.Read(programPath);

        foreach (var snippet in JwtValidationSnippets)
        {
            program.Should().Contain(snippet);
        }

        program.Should().Contain("UseAuthentication()");
        program.Should().Contain("UseAuthorization()");
    }

    [Fact]
    public void GrpcServer_ShouldRequireAuthorizationForHandlers()
    {
        var program = RepoPaths.Read("src/GrpcServer/Program.cs");

        program.Should().Contain("MapHandlers(h =>");
        program.Should().Contain("FallbackPolicy = new AuthorizationPolicyBuilder()");
        program.Should().Contain("RequireAuthenticatedUser()");
    }

    [Theory]
    [InlineData("src/WebApi/Program.cs")]
    [InlineData("src/IdentityApi/Program.cs")]
    public void BrowserFacingApiHosts_ShouldAllowConfiguredWebClientCorsPreflight(string programPath)
    {
        var program = RepoPaths.Read(programPath);
        var useCorsIndex = program.IndexOf("UseCors(\"CpnucleoWebClient\")", StringComparison.Ordinal);
        var useHealthChecksIndex = program.IndexOf("UseHealthChecks(\"/healthz\"", StringComparison.Ordinal);
        // IdentityApi authenticates inside UseIdentityServer() (identity cookie and protocol endpoints).
        var useAuthenticationIndex = program.IndexOf(programPath.Contains("IdentityApi", StringComparison.Ordinal) ? "UseIdentityServer()" : "UseAuthentication()", StringComparison.Ordinal);

        program.Should().Contain("AddCors(options =>");
        program.Should().Contain("CpnucleoWebClient");
        program.Should().Contain("Cors:AllowedOrigins");
        program.Should().Contain("https://app-cpnucleo.jonathanperis.dev");
        program.Should().Contain("AllowAnyHeader()");
        program.Should().Contain("AllowAnyMethod()");
        program.Should().Contain("UseRateLimiter()");
        useCorsIndex.Should().BeGreaterThanOrEqualTo(0);
        useHealthChecksIndex.Should().BeGreaterThan(useCorsIndex, "browser-run health checks call /healthz across subdomains and need CORS headers");
        useAuthenticationIndex.Should().BeGreaterThan(useCorsIndex, "CORS middleware must run before authentication/authorization so browser preflights are answered");
    }

    [Theory]
    [InlineData("src/WebApi/Program.cs")]
    [InlineData("src/IdentityApi/Program.cs")]
    [InlineData("src/GrpcServer/Program.cs")]
    public void ApiHosts_ShouldEnforceGlobalRateLimiting(string programPath)
    {
        var program = StripLineComments(RepoPaths.Read(programPath));
        var useRateLimiterIndex = program.IndexOf("UseRateLimiter()", StringComparison.Ordinal);
        var protectedPipelineIndex = programPath.Contains("GrpcServer", StringComparison.Ordinal)
            ? program.IndexOf("MapHandlers(h =>", StringComparison.Ordinal)
            : program.IndexOf(programPath.Contains("IdentityApi", StringComparison.Ordinal) ? "UseIdentityServer()" : "UseAuthentication()", StringComparison.Ordinal);

        program.Should().Contain("AddRateLimiter(options =>");
        program.Should().Contain("options.GlobalLimiter");
        program.Should().Contain("PartitionedRateLimiter.Create<HttpContext, string>");
        program.Should().Contain("RateLimitPartition.GetFixedWindowLimiter");
        program.Should().Contain("PermitLimit");
        program.Should().Contain("Window = TimeSpan.FromMinutes(1)");
        program.Should().Contain("QueueLimit");
        program.Should().Contain("context.Lease.TryGetMetadata(MetadataName.RetryAfter");
        program.Should().Contain("ApiErrorEnvelopeExtensions.WriteRateLimitRejectionAsync(");
        program.Should().NotContain("LoggerFactory.Create(logging =>", "rate-limit rejection logs must use the host logging pipeline so OpenTelemetry receives them");
        useRateLimiterIndex.Should().BeGreaterThanOrEqualTo(0);
        protectedPipelineIndex.Should().BeGreaterThan(useRateLimiterIndex, "global rate limiting must run before authenticated API endpoints/handlers");
    }

    [Theory]
    [InlineData("src/WebApi/Program.cs", "Cpnucleo Web API")]
    [InlineData("src/IdentityApi/Program.cs", "Cpnucleo Identity API")]
    public void BrowserFacingApis_ShouldPublishRichSwaggerDocumentation(string programPath, string title)
    {
        var program = RepoPaths.Read(programPath);

        program.Should().Contain(".SwaggerDocument(o =>");
        // WebApi takes bearer tokens; IdentityApi's own endpoints are the anonymous sign-in steps.
        program.Should().Contain(programPath.Contains("IdentityApi", StringComparison.Ordinal) ? "o.EnableJWTBearerAuth = false" : "o.EnableJWTBearerAuth = true");
        program.Should().Contain("o.ShortSchemaNames = true");
        program.Should().Contain("o.TagDescriptions");
        program.Should().Contain($"s.Title = \"{title}\"");
        program.Should().Contain("s.DocumentName = \"v1\"");
        program.Should().Contain("s.Description =");
        program.Should().Contain("s.Version = \"v1\"");
        program.Should().Contain("s.PostProcess += document =>");
        program.Should().Contain("document.Info.Contact");
        program.Should().Contain("document.Info.License");
        program.Should().Contain("document.Info.TermsOfService");
        program.Should().Contain("UseSwaggerGen();");
    }

    [Theory]
    [InlineData("src/IdentityApi/appsettings.json", "api")]
    [InlineData("src/IdentityApi/appsettings.Development.json", "api")]
    [InlineData("src/WebApi/appsettings.json", "api")]
    [InlineData("src/WebApi/appsettings.Development.json", "api")]
    [InlineData("src/WebApi/appsettings.Testing.json", "api")]
    [InlineData("src/GrpcServer/appsettings.json", "grpc")]
    [InlineData("src/GrpcServer/appsettings.Development.json", "grpc")]
    public void AuthConfiguration_ShouldUseCpnucleoJonathanPerisTechDomains(string appSettingsPath, string audienceHost)
    {
        var appSettings = RepoPaths.Read(appSettingsPath);

        appSettings.Should().Contain("\"Issuer\": \"https://identity-cpnucleo.jonathanperis.dev\"");
        // Each API host accepts only tokens issued for its own audience.
        appSettings.Should().Contain($"\"Audience\": \"https://{audienceHost}-cpnucleo.jonathanperis.dev\"");
        appSettings.Should().NotContain("peris-studio.dev");
    }

    [Fact]
    public void WebApiEndpoints_ShouldRequireAuthorizationByDefault()
    {
        var endpointFiles = Directory.GetFiles(RepoPaths.Path("src/WebApi/Endpoints"), "*.cs", SearchOption.AllDirectories);
        endpointFiles.Should().NotBeEmpty();

        var anonymousEndpoints = new List<string>();
        foreach (var path in endpointFiles)
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
            var hasAllowAnonymousCall = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Any(invocation => invocation.Expression switch
                {
                    IdentifierNameSyntax id => id.Identifier.ValueText == "AllowAnonymous",
                    MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText == "AllowAnonymous",
                    _ => false
                });
            var hasAllowAnonymousAttribute = root.DescendantNodes().OfType<AttributeSyntax>()
                .Any(attribute => attribute.Name.ToString() is "AllowAnonymous" or "AllowAnonymousAttribute"
                    or "Microsoft.AspNetCore.Authorization.AllowAnonymous" or "Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute");

            if (hasAllowAnonymousCall || hasAllowAnonymousAttribute)
                anonymousEndpoints.Add(Path.GetRelativePath(RepoPaths.Root, path));
        }

        anonymousEndpoints.OrderBy(p => p, StringComparer.Ordinal)
            .Should().BeEmpty("WebApi endpoints must require IdentityApi-issued bearer tokens");
    }

    [Fact]
    public void IdentityApi_ShouldBeAStandardOpenIdConnectServer()
    {
        var program = RepoPaths.Read("src/IdentityApi/Program.cs");

        // Lifetimes and client rules are covered behaviorally (Security.Unit.Tests, integration suite).
        IdentityApi.Oidc.OidcSettings.AccessTokenLifetime.Should().Be(TimeSpan.FromMinutes(30));
        IdentityApi.Oidc.OidcSettings.MaximumSessionLength.Should().Be(TimeSpan.FromHours(8));
        program.Should().Contain(".AddIdentityServer(options =>");
        program.Should().Contain("app.UseIdentityServer();");
        program.Should().Contain(".AddPersistedGrantStore<PersistedGrantStore>()");
        program.Should().Contain("AddTransient<IRefreshTokenService, ReuseDetectingRefreshTokenService>()");
        program.Should().Contain("AddSingleton<ISigningCredentialStore>");
        program.Should().Contain("options.Authentication.CookieSlidingExpiration = false");
        program.Should().NotContain("AddDeveloperSigningCredential", "keys come from the encrypted key ring or a pinned PEM");
        Directory.Exists(RepoPaths.Path("src/IdentityApi/Endpoints/Refresh")).Should().BeFalse("refresh is the standard token endpoint grant");
    }

    [Fact]
    public void WebClient_ShouldExpireInactiveSessionsAndRefreshActiveTokens()
    {
        var httpClient = RepoPaths.Read("src/WebClient/src/lib/api/http-client.ts");
        var authGuard = RepoPaths.Read("src/WebClient/src/components/AuthGuard.astro");

        httpClient.Should().Contain("sessionInactivityTimeoutMs = 15 * 60 * 1000");
        httpClient.Should().Contain("tokenRefreshLeadMs = 5 * 60 * 1000");
        httpClient.Should().Contain("grant_type: 'refresh_token'");
        httpClient.Should().Contain("/connect/endsession");
        httpClient.Should().Contain("/connect/revocation");
        httpClient.Should().Contain("lastActivityStorageKey");
        httpClient.Should().Contain("setupSessionActivityTracking");
        httpClient.Should().Contain("redirectToLoginForExpiredSession()");
        httpClient.Should().Contain("BroadcastChannel", "logging out in one tab must sign out the other tabs");
        httpClient.Should().Contain("subscribeToCrossTabLogout(showSignedOut)", "a tab signed out elsewhere must not silently sign back in");
        httpClient.Should().Contain("const onInactivityTimeout", "the inactivity timer must re-check the last real user activity");
        authGuard.Should().Contain("setupSessionActivityTracking()");
        authGuard.Should().Contain("signOut()");
        authGuard.Should().Contain("redirectToLoginForExpiredSession()", "expired sessions also end the identity session");
    }

    [Theory]
    [InlineData("src/WebApi/ServiceExtensions/ConfigureOpenTelemetryOptions.cs", "webapi")]
    [InlineData("src/IdentityApi/ServiceExtensions/ConfigureOpenTelemetryOptions.cs", "identityapi")]
    [InlineData("src/GrpcServer/ServiceExtensions/ConfigureOpenTelemetryOptions.cs", "grpcserver")]
    public void DotNetHosts_ShouldExportRichOpenTelemetrySignals(string telemetryPath, string projectName)
    {
        var telemetry = RepoPaths.Read(telemetryPath);
        var requiredSnippets = new[]
        {
            ".AddAspNetCoreInstrumentation(options =>",
            "options.RecordException = true",
            "EnrichWithHttpRequest",
            "http.request.host",
            "http.request.scheme",
            "http.request.protocol",
            "http.request.path",
            "http.request.query_string_length",
            "user_agent.original",
            "EnrichWithHttpResponse",
            "http.response.content_length",
            "http.response.content_type",
            "EnrichWithException",
            "exception.type",
            "OpenTelemetry:IncludeExceptionDetails",
            "http.request.method",
            ".AddHttpClientInstrumentation(options =>",
            "builder.Configuration[\"OTEL_TRACES_SAMPLER\"]",
            "OpenTelemetry:TraceSampleRatio",
            "TraceIdRatioBasedSampler",
            "SetSampler(new ParentBasedSampler(new AlwaysOnSampler()))",
            "options.Filter = context => !IsHealthProbe(context.Request.Path)",
            "path.StartsWithSegments(\"/healthz\", StringComparison.OrdinalIgnoreCase)",
            "path.StartsWithSegments(\"/readyz\", StringComparison.OrdinalIgnoreCase)",
            ".AddRuntimeInstrumentation()",
            ".AddProcessInstrumentation()",
            "Microsoft.AspNetCore.RateLimiting",
            "Microsoft.AspNetCore.Hosting",
            "Microsoft.AspNetCore.Server.Kestrel",
            "System.Net.Http",
            "System.Net.NameResolution",
            "Npgsql",
            ".AddNpgsql()",
            ".AddNpgsqlInstrumentation",
            "Logging.AddOpenTelemetry",
            "Logging.AddConsole()",
            "IncludeFormattedMessage",
            "IncludeScopes",
            "ParseStateValues",
            "SetResourceBuilder",
            "serviceNamespace: \"cpnucleo\"",
            "deployment.environment",
            "host.name",
            "process.id",
            "process.runtime.name",
            "os.description",
            $"[\"cpnucleo.project\"] = \"{projectName}\"",
            "OTEL_EXPORTER_OTLP_ENDPOINT"
        };

        foreach (var snippet in requiredSnippets)
        {
            telemetry.Should().Contain(snippet);
        }

        telemetry.Should().NotContain("SetSampler(new AlwaysOnSampler())", "a hard-coded sampler would override OTEL_TRACES_SAMPLER");
        telemetry.Should().NotContain(".AddEntityFrameworkCoreInstrumentation", "Npgsql already traces both Dapper and EF Core commands without duplicate overlapping spans");
    }

    [Theory]
    [InlineData("src/WebApi/appsettings.json")]
    [InlineData("src/IdentityApi/appsettings.json")]
    [InlineData("src/GrpcServer/appsettings.json")]
    public void DotNetHosts_ShouldMuteEntityFrameworkCoreInformationLogs(string appSettingsPath)
    {
        var appSettings = RepoPaths.Read(appSettingsPath);

        appSettings.Should().Contain("\"Microsoft.EntityFrameworkCore\": \"Warning\"");
    }

    [Fact]
    public void WebClient_ShouldSendServerTelemetryToCollector()
    {
        var packageJson = RepoPaths.Read("src/WebClient/package.json");
        var dockerfile = RepoPaths.Read("src/WebClient/Dockerfile");
        var previewServer = RepoPaths.Read("src/WebClient/scripts/preview.mjs");
        var telemetry = RepoPaths.Read("src/WebClient/scripts/otel.mjs");
        var appLayout = RepoPaths.Read("src/WebClient/src/layouts/AppLayout.astro");
        var themeBootScript = RepoPaths.Read("src/WebClient/src/components/ThemeBootScript.astro");
        var globalCss = RepoPaths.Read("src/WebClient/src/global.css");
        var loginPage = RepoPaths.Read("src/WebClient/src/pages/login.astro");
        var themeToggle = RepoPaths.Read("src/WebClient/src/components/ThemeToggle.astro");
        var dashboard = RepoPaths.Read("src/WebClient/src/pages/index.astro");
        var compose = RepoPaths.Read("compose.yaml");
        var prodCompose = RepoPaths.Read("compose.prod.yaml");

        foreach (var dependency in new[]
        {
            "@opentelemetry/sdk-node",
            "@opentelemetry/exporter-trace-otlp-http",
            "@opentelemetry/exporter-metrics-otlp-http",
            "@opentelemetry/exporter-logs-otlp-http",
            "@opentelemetry/auto-instrumentations-node"
        })
        {
            packageJson.Should().Contain(dependency);
        }

        previewServer.Should().Contain("./otel.mjs");
        telemetry.Should().Contain("service.name");
        telemetry.Should().Contain("WebClient-Cpnucleo");
        telemetry.Should().Contain("cpnucleo.project");
        telemetry.Should().Contain("webclient");
        telemetry.Should().Contain("OTEL_EXPORTER_OTLP_ENDPOINT");
        telemetry.Should().Contain("OTEL_EXPORTER_OTLP_HTTP_ENDPOINT");
        telemetry.Should().Contain("getNodeAutoInstrumentations");
        telemetry.Should().Contain("OTLPTraceExporter");
        telemetry.Should().Contain("OTLPMetricExporter");
        telemetry.Should().Contain("OTLPLogExporter");

        // Paper (light) is the default theme; the pre-paint script, the static markup and the toggle agree.
        appLayout.Should().Contain("<html lang=\"en\" data-theme=\"light\" style=\"color-scheme: light;\">");
        appLayout.Should().Contain("<ThemeBootScript />");
        themeBootScript.Should().Contain(": 'light';");
        globalCss.Should().Contain("--accent: 58% 0.19 34;");
        globalCss.Should().Contain("--accent-hover: 52% 0.18 33;");
        globalCss.Should().Contain(":root[data-theme='dark']");
        globalCss.Should().Contain("scrollbar-color: oklch(var(--scrollbar-thumb)) oklch(var(--canvas));");
        globalCss.Should().Contain("scrollbar-width: thin;");
        globalCss.Should().Contain("::-webkit-scrollbar");
        globalCss.Should().Contain("::-webkit-scrollbar-thumb:hover { background: oklch(var(--accent-hover)); }");
        appLayout.Should().NotContain("Built as a clear place to review work, people, data, and releases without reading code first.");
        loginPage.Should().Contain("<html lang=\"en\" data-theme=\"light\" style=\"color-scheme: light;\">");
        loginPage.Should().Contain("<ThemeBootScript />");
        themeToggle.Should().Contain("dataset.theme === 'dark'");
        themeToggle.Should().Contain("theme === 'light' ? 'paper' : 'night'");
        dashboard.Should().NotContain("Dark by default · light-ready");

        // Renovate may pin the base image digest (node:26.15.1-alpine@sha256:...).
        dockerfile.Should().MatchRegex(@"FROM node:26\.15\.1-alpine(@sha256:[0-9a-f]{64})? AS runtime");
        dockerfile.Should().Contain("CMD [\"node\", \"scripts/preview.mjs\"]");

        compose.Should().Contain("OTEL_EXPORTER_OTLP_HTTP_ENDPOINT: http://otel-collector:4318");
        prodCompose.Should().Contain("OTEL_EXPORTER_OTLP_HTTP_ENDPOINT: ${OTEL_EXPORTER_OTLP_HTTP_ENDPOINT:-http://otel-collector:4318}");
        // PUBLIC_* URLs are compiled into the static assets by the release build;
        // runtime variables in production Compose would have no effect.
        prodCompose.Should().NotContain("PUBLIC_WEBAPI_BASE_URL:");
        prodCompose.Should().NotContain("PUBLIC_IDENTITY_API_BASE_URL:");
        prodCompose.Should().NotContain("PUBLIC_IDENTITY_API_ISSUER:");

        var releaseWorkflow = RepoPaths.Read(".github/workflows/main-release.yml");
        releaseWorkflow.Should().Contain("PUBLIC_WEBAPI_BASE_URL=https://api-cpnucleo.jonathanperis.dev/api");
        releaseWorkflow.Should().Contain("PUBLIC_IDENTITY_API_BASE_URL=https://identity-cpnucleo.jonathanperis.dev/api");
        releaseWorkflow.Should().Contain("PUBLIC_IDENTITY_API_ISSUER=https://identity-cpnucleo.jonathanperis.dev");
        releaseWorkflow.Should().NotContain("PUBLIC_IDENTITY_API_BASE_URL=http://localhost:5200/api");
    }

    [Fact]
    public void MainReleasePipeline_ShouldRunProductionSmokeTestsAfterHostingerDeploy()
    {
        var releaseWorkflow = RepoPaths.Read(".github/workflows/main-release.yml");
        var smokeScript = RepoPaths.Read("scripts/smoke-production.sh");

        releaseWorkflow.Should().Contain("- name: Run production smoke tests");
        releaseWorkflow.Should().Contain("run: scripts/smoke-production.sh");

        var deployIndex = releaseWorkflow.IndexOf("- name: Deploy Hostinger project", StringComparison.Ordinal);
        var smokeIndex = releaseWorkflow.IndexOf("- name: Run production smoke tests", StringComparison.Ordinal);
        deployIndex.Should().BeGreaterThanOrEqualTo(0);
        smokeIndex.Should().BeGreaterThan(deployIndex, "production smoke tests must run after the Hostinger deploy step");

        releaseWorkflow.Should().Contain("CPNUCLEO_WEB_URL: ${{ secrets.CPNUCLEO_WEB_URL }}");
        releaseWorkflow.Should().Contain("CPNUCLEO_API_URL: ${{ secrets.CPNUCLEO_API_URL }}");
        releaseWorkflow.Should().Contain("CPNUCLEO_IDENTITY_URL: ${{ secrets.CPNUCLEO_IDENTITY_URL }}");
        releaseWorkflow.Should().Contain("CPNUCLEO_GRPC_HEALTH_URL: ${{ secrets.CPNUCLEO_GRPC_HEALTH_URL }}");

        smokeScript.Should().Contain("for attempt in {1..10}");
        smokeScript.Should().Contain("--max-time 10");
        smokeScript.Should().Contain("sleep 5");
        smokeScript.Should().Contain("check_url \"WebClient\" \"${CPNUCLEO_WEB_URL:-}\" \"200\" \"true\"");
        smokeScript.Should().Contain("check_url \"WebApi health\" \"${CPNUCLEO_API_URL%/}/healthz\" \"200\"");
        smokeScript.Should().Contain("check_url \"IdentityApi health\" \"${CPNUCLEO_IDENTITY_URL%/}/healthz\" \"200\"");
        smokeScript.Should().Contain("check_url \"Grpc health\" \"${CPNUCLEO_GRPC_HEALTH_URL}\" \"200\"");
    }

    [Fact]
    public void ApplicationContainers_ShouldCheckHealthzEveryMinute()
    {
        var compose = RepoPaths.Read("compose.yaml");
        var prodCompose = RepoPaths.Read("compose.prod.yaml");
        var apiProgram = RepoPaths.Read("src/WebApi/Program.cs");
        var identityProgram = RepoPaths.Read("src/IdentityApi/Program.cs");
        var grpcProgram = RepoPaths.Read("src/GrpcServer/Program.cs");
        var apiDockerfile = RepoPaths.Read("src/WebApi/Dockerfile");
        var identityDockerfile = RepoPaths.Read("src/IdentityApi/Dockerfile");
        var grpcDockerfile = RepoPaths.Read("src/GrpcServer/Dockerfile");
        var webClientDockerfile = RepoPaths.Read("src/WebClient/Dockerfile");

        compose.Should().Contain("interval: 1m");
        prodCompose.Should().Contain("interval: 1m");
        compose.Should().NotContain("interval: 10m");
        prodCompose.Should().NotContain("interval: 10m");
        compose.Should().Contain("start_period: 1m");
        prodCompose.Should().Contain("start_period: 1m");
        compose.Should().Contain("start_interval: 10s");
        prodCompose.Should().Contain("start_interval: 10s");
        compose.Should().Contain("/healthz");
        prodCompose.Should().Contain("/healthz");

        foreach (var program in new[] { apiProgram, identityProgram, grpcProgram })
        {
            program.Should().Contain("context.Request.Path.Value?.Equals(\"/healthz\", StringComparison.OrdinalIgnoreCase) == true");
            program.Should().Contain("app.Logger.LogInformation(\"GET /healthz {StatusCode}\", context.Response.StatusCode)");
        }

        apiDockerfile.Should().Contain("HEALTHCHECK --interval=1m");
        apiDockerfile.Should().Contain("GET /healthz HTTP/1.1");
        identityDockerfile.Should().Contain("HEALTHCHECK --interval=1m");
        identityDockerfile.Should().Contain("GET /healthz HTTP/1.1");
        grpcDockerfile.Should().Contain("HEALTHCHECK --interval=1m");
        grpcDockerfile.Should().Contain("GET /healthz HTTP/1.1");
        webClientDockerfile.Should().Contain("HEALTHCHECK --interval=1m");
        webClientDockerfile.Should().Contain("http://localhost:5030/healthz");
    }


    [Fact]
    public void SecurityAuditFindings_ShouldStayRemediated()
    {
        var deployWorkflow = RepoPaths.Read(".github/workflows/deploy.yml");
        var prodCompose = RepoPaths.Read("compose.prod.yaml");
        var webApiProgram = RepoPaths.Read("src/WebApi/Program.cs");
        var identityProgram = RepoPaths.Read("src/IdentityApi/Program.cs");
        var previewServer = RepoPaths.Read("src/WebClient/scripts/preview.mjs");

        TrackedFiles(".env*")
            .Where(file => !file.EndsWith(".example", StringComparison.Ordinal))
            .Should().BeEmpty("dotenv files with credentials must not be tracked (a local untracked .env is fine)");
        deployWorkflow.Should().Contain("pages-docs-deploy.yml@ce757b38d232b90b90ab3ae4947483ef564aa66d");
        deployWorkflow.Should().NotContain("secrets: inherit");
        prodCompose.Should().NotContain("seed-csv-cpnucleo:");
        foreach (var middleware in new[]
        {
            "cpnucleo-identity-headers",
            "cpnucleo-grpc-headers",
            "cpnucleo-web-headers",
            "cpnucleo-api-headers",
            "cpnucleo-grafana-headers"
        })
        {
            prodCompose.Should().Contain(middleware);
        }

        foreach (var program in new[] { webApiProgram, identityProgram })
        {
            program.Should().Contain("Strict-Transport-Security");
            program.Should().Contain("X-Content-Type-Options");
            program.Should().Contain("X-Frame-Options");
            program.Should().Contain("Referrer-Policy");
            program.Should().Contain("Content-Security-Policy");
        }

        webApiProgram.Should().Contain("AddPolicy(\"UserAdministration\"");
        webApiProgram.Should().Contain("RequireClaim(CpnucleoClaimTypes.Subject)");
        previewServer.Should().Contain("securityHeaders");
        previewServer.Should().Contain("Content-Security-Policy");
    }

    [Fact]
    public void IdentityApi_ShouldRegisterFastEndpointsOnce()
    {
        var program = RepoPaths.Read("src/IdentityApi/Program.cs");
        var registrationCount = CountInvocationExpressions(program, "AddFastEndpoints");

        registrationCount.Should().Be(1);
    }

    [Theory]
    [InlineData("src/WebApi/Program.cs")]
    [InlineData("src/IdentityApi/Program.cs")]
    public void ApiProjects_ShouldUseGlobalFastEndpointsApiRoutePrefix(string programPath)
    {
        var program = RepoPaths.Read(programPath);

        program.Should().Contain("app.UseFastEndpoints(c =>");
        program.Should().Contain("c.Endpoints.RoutePrefix = \"api\";");
        // Validation failures share the error envelope with every other error.
        program.Should().Contain("ApiErrors.ValidationResponse(");
        program.Should().Contain("c.Errors.ContentType = \"application/json\";");
    }

    [Fact]
    public void ApiHosts_ShouldConfigureFastEndpointsIdentically()
    {
        // FastEndpoints applies UseFastEndpoints settings once per process. The integration tests host
        // WebApi and IdentityApi together, so a setting only one host had would silently not be tested.
        static string Block(string programPath)
        {
            var program = RepoPaths.Read(programPath);
            var start = program.IndexOf("app.UseFastEndpoints(c =>", StringComparison.Ordinal);
            start.Should().BeGreaterThanOrEqualTo(0, $"{programPath} configures FastEndpoints");
            return program[start..program.IndexOf("\n});", start, StringComparison.Ordinal)];
        }

        Block("src/IdentityApi/Program.cs").Should().Be(Block("src/WebApi/Program.cs"));
    }

    [Theory]
    [InlineData("src/WebApi/Endpoints")]
    [InlineData("src/IdentityApi/Endpoints")]
    public void FastEndpoints_ShouldNotHardCodeApiRoutePrefix(string endpointsPath)
    {
        var endpointFiles = Directory.GetFiles(RepoPaths.Path(endpointsPath), "*.cs", SearchOption.AllDirectories);
        var filesWithHardCodedPrefix = endpointFiles
            .Where(path => HttpVerbRouteMethods.Any(method => File.ReadAllText(path).Contains($"{method}(\"/api", StringComparison.Ordinal)))
            .Select(path => Path.GetRelativePath(RepoPaths.Root, path))
            .ToArray();

        filesWithHardCodedPrefix.Should().BeEmpty();
    }

    [Fact]
    public void FastEndpointsGroups_ShouldConfigureInConstructorWithoutVirtualOverride()
    {
        var webApiGroups = typeof(WebApi.Endpoints.Project.ProjectGroup).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(FastEndpoints.Group)) && !t.IsAbstract)
            .ToArray();
        var identityGroups = typeof(IdentityApi.Endpoints.Account.IdentityAccountGroup).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(FastEndpoints.Group)) && !t.IsAbstract)
            .ToArray();

        var expectedWebApiFolders = Directory.GetDirectories(RepoPaths.Path("src/WebApi/Endpoints"))
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        expectedWebApiFolders.Should().NotBeEmpty();

        webApiGroups.Should().HaveCount(expectedWebApiFolders.Length, "each WebApi endpoint domain configures its shared Group");
        identityGroups.Should().ContainSingle(g => g.Name == "IdentityAccountGroup");

        foreach (var folder in expectedWebApiFolders)
        {
            webApiGroups.Should().Contain(g => g.Namespace == $"WebApi.Endpoints.{folder}",
                $"WebApi.Endpoints.{folder} must configure a FastEndpoints 9 Group");
        }

        foreach (var group in webApiGroups.Concat(identityGroups))
        {
            group.IsSealed.Should().BeTrue($"{group.FullName} should be sealed");
            group.GetMethod("Configure", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Should().BeNull($"{group.FullName} must call Configure(...) in its constructor in FastEndpoints 9");
        }
    }

    [Fact]
    public void ApiHosts_ShouldRegisterReflectionCacheBeforeUseFastEndpoints_AndWebApiShouldRegisterListingPostProcessor()
    {
        var webApiProgram = RepoPaths.Read("src/WebApi/Program.cs");
        var identityProgram = RepoPaths.Read("src/IdentityApi/Program.cs");

        var webApiReflectionIndex = webApiProgram.IndexOf("WebApi.GeneratedReflection.AddFromWebApi(", StringComparison.Ordinal);
        var webApiUseFastEndpointsIndex = webApiProgram.IndexOf("app.UseFastEndpoints(", StringComparison.Ordinal);
        webApiReflectionIndex.Should().BeGreaterThanOrEqualTo(0);
        webApiUseFastEndpointsIndex.Should().BeGreaterThan(webApiReflectionIndex, "ReflectionCache must be populated before UseFastEndpoints");
        webApiProgram.Should().Contain("ReflectionCache");
        webApiProgram.Should().Contain("ListingNotificationPostProcessor");

        var identityReflectionIndex = identityProgram.IndexOf("IdentityApi.GeneratedReflection.AddFromIdentityApi(", StringComparison.Ordinal);
        var identityUseFastEndpointsIndex = identityProgram.IndexOf("app.UseFastEndpoints(", StringComparison.Ordinal);
        identityReflectionIndex.Should().BeGreaterThanOrEqualTo(0);
        identityUseFastEndpointsIndex.Should().BeGreaterThan(identityReflectionIndex, "ReflectionCache must be populated before UseFastEndpoints");
        identityProgram.Should().Contain("ReflectionCache");
    }

    [Fact]
    public void ApiHostsAndInfrastructure_ShouldNotReferenceBogusOrSeeding()
    {
        var assemblies = new[]
        {
            typeof(Infrastructure.DependencyInjection).Assembly,
            typeof(WebApi.Endpoints.Project.CreateProject.Endpoint).Assembly,
            typeof(IdentityApi.Endpoints.Account.Login.Endpoint).Assembly,
            typeof(GrpcServer.Handlers.Project.CreateProjectHandler).Assembly
        };

        foreach (var assembly in assemblies)
        {
            var referenced = assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
            referenced.Should().NotContain(name => name.Contains("Bogus", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Infrastructure.Seeding", StringComparison.OrdinalIgnoreCase),
                $"{assembly.GetName().Name} must not depend on Bogus or Infrastructure.Seeding");
        }

        foreach (var csproj in new[]
        {
            "src/Infrastructure/Infrastructure.csproj",
            "src/WebApi/WebApi.csproj",
            "src/IdentityApi/IdentityApi.csproj",
            "src/GrpcServer/GrpcServer.csproj"
        })
        {
            var xml = XDocument.Load(RepoPaths.Path(csproj));
            xml.Descendants("PackageReference").Select(e => e.Attribute("Include")?.Value)
                .Should().NotContain("Bogus", $"{csproj} must not reference Bogus");
            xml.Descendants("ProjectReference").Select(e => e.Attribute("Include")?.Value)
                .Should().NotContain(include => include != null && include.Contains("Infrastructure.Seeding", StringComparison.Ordinal),
                    $"{csproj} must not reference Infrastructure.Seeding");
        }
    }

    private static string[] TrackedFiles(string pathSpec)
    {
        using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", ["ls-files", "--", pathSpec])
        {
            WorkingDirectory = RepoPaths.Root,
            RedirectStandardOutput = true,
            UseShellExecute = false
        })!;
        var output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        git.ExitCode.Should().Be(0, "the architecture tests run inside the git checkout");
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool IsSourceProject(string repositoryRoot, string path) =>
        !Path.GetRelativePath(repositoryRoot, path)
            .Split(Path.DirectorySeparatorChar)
            .Any(segment => segment is "bin" or "obj" || segment.StartsWith('.'));

    private static string StripLineComments(string value)
    {
        return string.Join(Environment.NewLine, value
            .Split('\n')
            .Select(StripLineComment));
    }

    private static string StripLineComment(string line)
    {
        var inSingleQuote = false;
        var inDoubleQuote = false;
        var isEscaped = false;

        for (var i = 0; i < line.Length - 1; i++)
        {
            var current = line[i];

            if (isEscaped)
            {
                isEscaped = false;
                continue;
            }

            if (current == '\\' && (inSingleQuote || inDoubleQuote))
            {
                isEscaped = true;
                continue;
            }

            if (current == '\'' && !inDoubleQuote)
            {
                inSingleQuote = !inSingleQuote;
                continue;
            }

            if (current == '"' && !inSingleQuote)
            {
                inDoubleQuote = !inDoubleQuote;
                continue;
            }

            if (!inSingleQuote && !inDoubleQuote && current == '/' && line[i + 1] == '/')
            {
                return line[..i];
            }
        }

        return line;
    }

    private static int CountInvocationExpressions(string value, string methodName)
    {
        var root = CSharpSyntaxTree.ParseText(value).GetRoot();

        return root
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Count(invocation => invocation.Expression switch
            {
                IdentifierNameSyntax identifier => identifier.Identifier.ValueText == methodName,
                MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText == methodName,
                _ => false
            });
    }
}
