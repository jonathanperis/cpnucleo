var builder = WebApplication.CreateSlimBuilder(args);

if (args.Contains("--migrate-database", StringComparer.OrdinalIgnoreCase))
{
    await using var database = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(builder.Configuration["DB_CONNECTION_STRING"] ?? throw new InvalidOperationException("DB_CONNECTION_STRING is required.")).Options);
    // Data migrations such as DemoWorkspaceNames rewrite large demo datasets; the 30-second default is too short.
    database.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
    // Their PostgreSQL notices (row counts) go to the container log, where the deploy reports them.
    ((NpgsqlConnection)database.Database.GetDbConnection()).Notice += (_, notice) => Console.WriteLine($"[migrate] {notice.Notice.MessageText}");
    await database.Database.MigrateAsync();
    try
    {
        Console.WriteLine($"[migrate] {await DemoWorkspaceNames.ReportAsync((NpgsqlConnection)database.Database.GetDbConnection())}");
    }
    catch (NpgsqlException exception)
    {
        Console.WriteLine($"[migrate] Demo workspace names: report skipped ({exception.Message})");
    }
    return;
}

builder.ConfigureOpenTelemetry();

var allowedCorsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() is { Length: > 0 } configuredOrigins
        ? configuredOrigins
        : ["https://app-cpnucleo.jonathanperis.dev"];

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        // Signing keys come from IdentityApi's discovery document (JWKS); none are configured here.
        options.MetadataAddress = JwtKeys.MetadataAddress(builder.Configuration);
        options.RequireHttpsMetadata = JwtKeys.RequireHttpsMetadata(builder.Configuration);
        options.TokenValidationParameters = JwtKeys.ValidationParameters(builder.Configuration);
        options.Events = new JwtBearerEvents
        {
            // Signature and lifetime are not enough: reject tokens whose account was deactivated,
            // whose credentials changed, or whose admin claim is no longer configured.
            OnTokenValidated = async context =>
            {
                var failure = await context.HttpContext.RequestServices.GetRequiredService<TokenSessionValidator>()
                    .ValidateAsync(context.Principal!, context.HttpContext.RequestAborted);
                if (failure is not null) context.Fail(failure);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("UserAdministration", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(CpnucleoClaimTypes.Subject)
        .RequireClaim(CpnucleoClaimTypes.Admin, "true"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("CpnucleoWebClient", policy =>
    {
        policy
            .WithOrigins(allowedCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            // Lets the browser client read how long to wait after a 429.
            .WithExposedHeaders("Retry-After");
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300, // A dashboard and CRUD forms issue several requests per screen
                Window = TimeSpan.FromMinutes(1), // Per 1-minute window
                QueueLimit = 20, // Queue up to 20 additional requests
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst, // Process oldest requests first
                AutoReplenishment = true // Default: automatically replenish permits
            }));

    // Global cap on concurrent password verifications (self-service password changes).
    options.AddConcurrencyLimiter(WebApi.Endpoints.Account.ChangePassword.Endpoint.ConcurrencyPolicy, limiter =>
    {
        limiter.PermitLimit = 4;
        limiter.QueueLimit = 16;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    options.OnRejected = (context, cancellationToken) => ApiErrorEnvelopeExtensions.WriteRateLimitRejectionAsync(
        context.HttpContext,
        context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : null,
        "WebApi.RateLimiting",
        cancellationToken);
});

builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ListingChangeNotifier>();
builder.Services.AddSingleton<ListingNotificationPostProcessor>();
builder.Services.AddSingleton<PasswordChangeThrottle>();

builder.Services
    // Only this host's endpoints, validators and groups, listed at compile time by FastEndpoints.Generator
    // (no assembly scanning): other API assemblies loaded in the same process must not be mapped.
    .AddFastEndpoints(WebApi.DiscoveredTypes.All)
    .SwaggerDocument(o =>
    {
        o.EnableJWTBearerAuth = true;
        o.ShortSchemaNames = true;
        o.RemoveEmptyRequestSchema = true;
        o.ExcludeNonFastEndpoints = true;
        // Endpoints tag themselves (WithTags); route-segment auto-tagging would add a second tag.
        o.AutoTagPathSegmentIndex = 0;
        o.TagDescriptions = tags =>
        {
            tags["Account"] = "The signed-in user's own profile and password.";
            tags["Appointments"] = "Manage appointments and scheduling records.";
            tags["Assignments"] = "Manage work assignments and ownership.";
            tags["AssignmentImpediments"] = "Track impediments attached to assignments.";
            tags["AssignmentTypes"] = "Manage assignment classification data.";
            tags["Impediments"] = "Manage project and workflow blockers.";
            tags["Organizations"] = "Manage tenant organizations.";
            tags["Projects"] = "Manage projects and project metadata.";
            tags["Users"] = "Manage users exposed by the Web API.";
            tags["UserAssignments"] = "Manage user-to-assignment relationships.";
            tags["UserProjects"] = "Manage user-to-project relationships.";
            tags["Workflows"] = "Manage workflow definitions and transitions.";
        };
        o.DocumentSettings = s =>
        {
            s.DocumentName = "v1";
            s.Title = "Cpnucleo Web API";
            s.Description = "Authenticated REST API for Cpnucleo project, workflow, assignment, organization, and user management.";
            s.Version = "v1";
            s.SchemaSettings.SchemaNameGenerator = new SchemaNameGenerator();
            s.OperationProcessors.Add(new PaginationQueryProcessor());
            s.OperationProcessors.Add(new ErrorResponsesProcessor());
            // Added to (not replacing) FastEndpoints' own post-processing, which emits the tag descriptions.
            s.PostProcess += document =>
            {
                document.Info.Contact = new NSwag.OpenApiContact
                {
                    Name = "Cpnucleo API Support",
                    Url = "https://app-cpnucleo.jonathanperis.dev"
                };
                document.Info.License = new NSwag.OpenApiLicense
                {
                    Name = "MIT",
                    Url = "https://app-cpnucleo.jonathanperis.dev"
                };
                document.Info.TermsOfService = "https://app-cpnucleo.jonathanperis.dev";
                // List operations describe pagination as flat query keys (PaginationQueryProcessor).
                document.Components.Schemas.Remove(nameof(PaginationParams));
            };
        };
    });

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseForwardedHeaders();

app.Use(async (context, next) =>
{
    // Added when the response starts, so error responses written after a Response.Clear() keep them.
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.TryAdd("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
        context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
        context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
        context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
        if (context.Request.Path.StartsWithSegments("/swagger"))
            context.Response.Headers.TryAdd("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'");
        else context.Response.Headers.TryAdd("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'; base-uri 'none'");
        return Task.CompletedTask;
    });

    await next();

    if (context.Request.Path.Value?.Equals("/healthz", StringComparison.OrdinalIgnoreCase) == true)
    {
        app.Logger.LogInformation("GET /healthz {StatusCode}", context.Response.StatusCode);
    }
});

app.UseCors("CpnucleoWebClient");
app.UseApiErrorEnvelope();

app.UseHealthChecks("/healthz", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
app.UseHealthChecks("/readyz");

app.UseRateLimiter();

app.UseAuthentication();

app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        !context.User.HasClaim(claim => claim.Type == CpnucleoClaimTypes.Subject && !string.IsNullOrWhiteSpace(claim.Value)))
    {
        await ApiErrors.WriteAsync(context, StatusCodes.Status401Unauthorized, "Authenticated tokens must include a subject claim.");
        return;
    }

    if (context.Request.AcceptsServerSentEvents() && long.TryParse(context.User.FindFirst("exp")?.Value, out var expiresAt))
    {
        var remaining = DateTimeOffset.FromUnixTimeSeconds(expiresAt) - DateTimeOffset.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            await ApiErrors.WriteAsync(context, StatusCodes.Status401Unauthorized, "The access token has expired.", cancellationToken: context.RequestAborted);
            return;
        }

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        lifetime.CancelAfter(remaining);
        var original = context.RequestAborted;
        context.RequestAborted = lifetime.Token;
        try
        {
            await next();
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested && !original.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                await ApiErrors.WriteAsync(context, StatusCodes.Status401Unauthorized, "The access token has expired.", cancellationToken: CancellationToken.None);
            }
        }
        finally
        {
            context.RequestAborted = original;
        }
        return;
    }

    await next();
});

app.UseAuthorization();
app.UseInfrastructure();
app.UseMiddleware<ElapsedTimeMiddleware>();
WebApi.GeneratedReflection.AddFromWebApi(app.Services.GetRequiredService<FastEndpoints.Config>().Binding.ReflectionCache);
// FastEndpoints applies this configuration once per process, and the integration tests host WebApi
// and IdentityApi together: keep the block identical in both hosts (FastEndpointsConfigurationTests).
app.UseFastEndpoints(c =>
{
    c.Endpoints.RoutePrefix = "api";
    // Build validators, binders and compiled delegates at startup, before /readyz reports ready.
    c.Endpoints.Warmup();
    // Operation ids and route names are the feature folder (UpdateProject); every class is named Endpoint.
    c.Endpoints.NameGenerator = context => context.EndpointType.Namespace!.Split('.')[^1];
    // Validation failures use the same envelope, message and content type as every other error.
    c.Errors.ContentType = "application/json";
    c.Errors.ProducesMetadataType = typeof(ApiErrorResponse);
    c.Errors.ResponseBuilder = (failures, _, statusCode) =>
        ApiErrors.ValidationResponse(statusCode, failures.Select(failure => (failure.PropertyName, failure.ErrorMessage)));
});

app.MapGet("/", () => "Hello World!");

app.UseSwaggerGen();

app.Run();
