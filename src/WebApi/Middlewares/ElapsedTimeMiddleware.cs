namespace WebApi.Middlewares;

public class ElapsedTimeMiddleware(RequestDelegate next, ILogger<ElapsedTimeMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var isDebug = logger.IsEnabled(LogLevel.Debug);
        string? method = null;
        string? path = null;

        if (isDebug)
        {
            method = context.Request.Method.Replace("\r", string.Empty).Replace("\n", string.Empty);
            path = context.Request.Path.ToString().Replace("\r", string.Empty).Replace("\n", string.Empty);
            logger.LogDebug("Request {Method} {Path} starting.", method, path);
        }

        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            var elapsedTimeMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

            if (isDebug)
            {
                logger.LogDebug("Request {Method} {Path} executed in {ElapsedTime} ms.", method, path, elapsedTimeMs);
            }

            // Save the elapsed time in HttpContext.Items for access by subsequent middleware.
            context.Items["ElapsedTime"] = elapsedTimeMs;
        }
    }
}
