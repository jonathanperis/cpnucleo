using Microsoft.Extensions.Logging;
using WebApi.Middlewares;

namespace WebApi.Unit.Tests.Common.Middlewares;

public class ElapsedTimeMiddlewareTests
{
    [Test]
    public async Task InvokeAsync_RecordsElapsedTimeAndSkipsLogging_WhenDebugIsDisabled()
    {
        var logger = new RecordingLogger<ElapsedTimeMiddleware>(LogLevel.Information);
        var middleware = new ElapsedTimeMiddleware(_ => Task.CompletedTask, logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/projects";

        await middleware.InvokeAsync(context);

        context.Items.ShouldContainKey("ElapsedTime");
        context.Items["ElapsedTime"].ShouldBeOfType<double>().ShouldBeGreaterThanOrEqualTo(0);
        logger.Entries.ShouldBeEmpty();
    }

    [Test]
    public async Task InvokeAsync_LogsSanitizedStartAndEndAtDebug_WhenDebugIsEnabled()
    {
        var logger = new RecordingLogger<ElapsedTimeMiddleware>(LogLevel.Debug);
        var middleware = new ElapsedTimeMiddleware(_ => Task.CompletedTask, logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET\r\n";
        context.Request.Path = "/api/projects";

        await middleware.InvokeAsync(context);

        context.Items.ShouldContainKey("ElapsedTime");
        logger.Entries.Count.ShouldBe(2);
        logger.Entries.ShouldAllBe(entry => entry.Level == LogLevel.Debug);
        logger.Entries[0].Message.ShouldBe("Request GET /api/projects starting.");
        logger.Entries[1].Message.ShouldStartWith("Request GET /api/projects executed in ");
    }

    private sealed class RecordingLogger<T>(LogLevel minimumLevel) : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= minimumLevel;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }
}
