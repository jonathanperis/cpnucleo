using System.Net;
using Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Security.Unit.Tests;

public class ForwardedHeadersOptionsTests
{
    private const string DummyConnectionString = "Host=localhost;Database=cpnucleo_test;Username=u;Password=p";

    [Test]
    public async Task DefaultConfiguration_TrustsLoopbackOnly_EvenWhenForwardedHeadersEnvEnabled()
    {
        var previous = Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED");
        Environment.SetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");
        try
        {
            var builder = WebApplication.CreateBuilder();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DB_CONNECTION_STRING"] = DummyConnectionString
            });
            builder.Services.AddInfrastructure(builder.Configuration);
            // Simulate host-specific ForwardLimit=1 override and a late wildcard Configure registration.
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardLimit = 1;
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();
            });

            await using var app = builder.Build();
            var options = app.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>();

            options.Value.ForwardLimit.ShouldBe(1);
            options.Value.KnownIPNetworks.Select(static n => n.ToString()).ShouldBe(["127.0.0.0/8", "::1/128"], ignoreOrder: true);
            options.Value.KnownIPNetworks.Any(n => n.Contains(IPAddress.Parse("172.17.0.5"))).ShouldBeFalse();

            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse("172.17.0.5");
            context.Request.Headers["X-Forwarded-For"] = "203.0.113.9";

            var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, options);
            await middleware.Invoke(context);

            context.Connection.RemoteIpAddress.ShouldBe(IPAddress.Parse("172.17.0.5"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED", previous);
        }
    }

    [Test]
    public async Task ConfiguredKnownNetworks_AllowsSpecifiedProxyRange()
    {
        var previous = Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED");
        Environment.SetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");
        try
        {
            var builder = WebApplication.CreateBuilder();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DB_CONNECTION_STRING"] = DummyConnectionString,
                ["ForwardedHeaders:KnownNetworks:0"] = "172.16.0.0/12",
                ["ForwardedHeaders:KnownNetworks:1"] = "127.0.0.0/8"
            });
            builder.Services.AddInfrastructure(builder.Configuration);

            await using var app = builder.Build();
            var options = app.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>();

            options.Value.KnownIPNetworks.Any(n => n.Contains(IPAddress.Parse("172.17.0.5"))).ShouldBeTrue();

            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse("172.17.0.5");
            context.Request.Headers["X-Forwarded-For"] = "203.0.113.9";

            var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, options);
            await middleware.Invoke(context);

            context.Connection.RemoteIpAddress.ShouldBe(IPAddress.Parse("203.0.113.9"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED", previous);
        }
    }
}
