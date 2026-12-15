namespace IdentityApi.ServiceExtensions;

public static class ConfigureOpenTelemetryOptions
{
    private const string DefaultOtlpEndpoint = "http://localhost:4317";

    public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        var includeExceptionDetails = builder.Configuration.GetValue("OpenTelemetry:IncludeExceptionDetails", false);

        builder.Services.Configure<AspNetCoreTraceInstrumentationOptions>(
            builder.Configuration.GetSection("AspNetCoreInstrumentation"));

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => ConfigureResource(builder, resource))
            .WithTracing(tracing =>
            {
                // The SDK honors OTEL_TRACES_SAMPLER/OTEL_TRACES_SAMPLER_ARG only when no
                // sampler is set in code, so set the default only when it is absent.
                if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_TRACES_SAMPLER"]))
                {
                    var sampleRatio = builder.Configuration.GetValue<double?>("OpenTelemetry:TraceSampleRatio");
                    if (sampleRatio is >= 0.0 and < 1.0)
                    {
                        tracing.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(sampleRatio.Value)));
                    }
                    else
                    {
                        tracing.SetSampler(new ParentBasedSampler(new AlwaysOnSampler()));
                    }
                }

                tracing
                    // Open.IdentityServer spans (token issuance, validation, stores).
                    .AddSource("Open.IdentityServer", "Open.IdentityServer.Services", "Open.IdentityServer.Stores", "Open.IdentityServer.Validation")
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        // Liveness/readiness probes run every minute per container; keep them out of traces.
                        options.Filter = context => !IsHealthProbe(context.Request.Path);
                        options.RecordException = true;
                        options.EnrichWithHttpRequest = (activity, request) =>
                        {
                            activity.SetTag("http.request.method", request.Method);
                            activity.SetTag("http.request.host", request.Host.Value);
                            activity.SetTag("http.request.scheme", request.Scheme);
                            activity.SetTag("http.request.protocol", request.Protocol);
                            activity.SetTag("http.request.path", request.Path.Value);
                            activity.SetTag("http.request.query_string_length", request.QueryString.Value?.Length ?? 0);
                            activity.SetTag("user_agent.original", request.Headers.UserAgent.ToString());
                        };
                        options.EnrichWithHttpResponse = (activity, response) =>
                        {
                            activity.SetTag("http.response.content_length", response.ContentLength);
                            activity.SetTag("http.response.content_type", response.ContentType);
                        };
                        options.EnrichWithException = (activity, exception) =>
                        {
                            activity.SetTag("exception.type", exception.GetType().FullName);
                            if (includeExceptionDetails)
                            {
                                activity.SetTag("exception.message", exception.Message);
                                activity.SetTag("exception.stacktrace", exception.StackTrace);
                            }
                        };
                    })
                    .AddHttpClientInstrumentation(options =>
                    {
                        options.RecordException = true;
                        options.EnrichWithHttpRequestMessage = (activity, request) =>
                        {
                            activity.SetTag("http.request.method", request.Method.Method);
                            activity.SetTag("http.request.host", request.RequestUri?.Host);
                            activity.SetTag("http.request.path", request.RequestUri?.AbsolutePath);
                        };
                        options.EnrichWithHttpResponseMessage = (activity, response) =>
                        {
                            activity.SetTag("http.response.content_length", response.Content.Headers.ContentLength);
                            activity.SetTag("http.response.content_type", response.Content.Headers.ContentType?.MediaType);
                        };
                        options.EnrichWithException = (activity, exception) =>
                        {
                            activity.SetTag("exception.type", exception.GetType().FullName);
                            if (includeExceptionDetails)
                            {
                                activity.SetTag("exception.message", exception.Message);
                                activity.SetTag("exception.stacktrace", exception.StackTrace);
                            }
                        };
                    })
                    // Npgsql already instruments every PostgreSQL command (both Dapper and EF Core),
                    // so omitting EF Core command instrumentation avoids duplicate overlapping DB spans.
                    .AddNpgsql()
                    .AddOtlpExporter(options => ConfigureOtlpExporter(builder, options));
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddProcessInstrumentation()
                    .AddMeter(
                        "Microsoft.AspNetCore.RateLimiting",
                        "Microsoft.AspNetCore.Hosting",
                        "Microsoft.AspNetCore.Server.Kestrel",
                        "System.Net.Http",
                        "System.Net.NameResolution",
                        "Npgsql",
                        "Open.IdentityServer")
                    .AddNpgsqlInstrumentation(_ => { })
                    .AddOtlpExporter(options => ConfigureOtlpExporter(builder, options));
            });

        builder.Logging.AddConsole();
        builder.Logging.AddOpenTelemetry(options =>
        {
            var loggingSection = builder.Configuration.GetSection("Logging:OpenTelemetry");
            options.IncludeFormattedMessage = loggingSection.GetValue("IncludeFormattedMessage", true);
            options.IncludeScopes = loggingSection.GetValue("IncludeScopes", true);
            options.ParseStateValues = loggingSection.GetValue("ParseStateValues", true);

            var resourceBuilder = ResourceBuilder.CreateDefault();
            ConfigureResource(builder, resourceBuilder);
            options.SetResourceBuilder(resourceBuilder);

            options.AddOtlpExporter(otlpOptions => ConfigureOtlpExporter(builder, otlpOptions));
        });

        return builder;
    }

    private static bool IsHealthProbe(PathString path) =>
        path.StartsWithSegments("/healthz", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/readyz", StringComparison.OrdinalIgnoreCase);

    private static void ConfigureResource(IHostApplicationBuilder builder, ResourceBuilder resource)
    {
        var assembly = typeof(Program).Assembly.GetName();
        var serviceName = builder.Configuration.GetValue("ServiceName", "Identity-Cpnucleo");
        var environmentName = builder.Environment.EnvironmentName;

        resource
            .AddService(
                serviceName: serviceName,
                serviceNamespace: "cpnucleo",
                serviceVersion: assembly.Version?.ToString() ?? "unknown",
                serviceInstanceId: Environment.MachineName)
            .AddAttributes(new Dictionary<string, object>
            {
                ["deployment.environment"] = environmentName,
                ["host.name"] = Environment.MachineName,
                ["process.id"] = Environment.ProcessId,
                ["process.runtime.name"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                ["os.description"] = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                ["cpnucleo.project"] = "identityapi"
            });
    }

    private static void ConfigureOtlpExporter(IHostApplicationBuilder builder, OpenTelemetry.Exporter.OtlpExporterOptions options)
    {
        var endpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        options.Endpoint = new Uri(string.IsNullOrWhiteSpace(endpoint) ? DefaultOtlpEndpoint : endpoint);
    }
}
