namespace WebApi.Common.Extensions;

public static class ListingSseExtensions
{
    internal static readonly TimeSpan DefaultRefreshInterval = TimeSpan.FromSeconds(15);

    public static bool AcceptsServerSentEvents(this HttpRequest request) =>
        request.Headers.Accept
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .SelectMany(value => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(ParseMediaType)
            .Where(mediaType => mediaType is not null)
            .Select(mediaType => mediaType!)
            .Any(mediaType =>
                "text/event-stream".Equals(mediaType.MediaType, StringComparison.OrdinalIgnoreCase) &&
                mediaType.Quality is null or > 0);

    private static MediaTypeWithQualityHeaderValue? ParseMediaType(string part) =>
        MediaTypeWithQualityHeaderValue.TryParse(part, out var mediaType) ? mediaType : null;

    /// <summary>
    /// Streams the current request's live listing as server-sent <c>listing</c> events through
    /// FastEndpoints, which marks the response started, disables proxy buffering, numbers the events
    /// and ends the stream on application shutdown. Before every refresh the caller's session is
    /// validated again, so a deactivated account or revoked admin stops receiving data within one refresh.
    /// </summary>
    public static Task ListingStreamAsync<TResponse>(
        this IResponseSender sender,
        string resource,
        Func<CancellationToken, Task<TResponse>> getSnapshot,
        ListingChangeNotifier listingChanges,
        ILogger logger,
        CancellationToken cancellationToken) where TResponse : notnull
    {
        var context = sender.HttpContext;
        var sessions = context.RequestServices.GetRequiredService<TokenSessionValidator>();
        var stream = CreateListingStream(resource, getSnapshot, listingChanges, logger, cancellationToken,
            async token => await sessions.ValidateAsync(context.User, bypassCache: true, token) is null,
            onHeartbeat: async token =>
            {
                await context.Response.WriteAsync(": keepalive\n\n", token);
                await context.Response.Body.FlushAsync(token);
            });
        return context.Response.SendEventStreamAsync("listing", stream, cancellationToken);
    }

    public static IAsyncEnumerable<TResponse> CreateListingStream<TResponse>(
        string resource,
        Func<CancellationToken, Task<TResponse>> getSnapshot,
        ListingChangeNotifier listingChanges,
        ILogger logger,
        CancellationToken cancellationToken,
        Func<CancellationToken, Task<bool>>? sessionIsValid = null,
        Func<CancellationToken, Task>? onHeartbeat = null,
        TimeSpan? refreshInterval = null) =>
        ReadListingSnapshots(resource, getSnapshot, listingChanges, logger, sessionIsValid, onHeartbeat, refreshInterval ?? DefaultRefreshInterval, cancellationToken);

    private static async IAsyncEnumerable<TResponse> ReadListingSnapshots<TResponse>(
        string resource,
        Func<CancellationToken, Task<TResponse>> getSnapshot,
        ListingChangeNotifier listingChanges,
        ILogger logger,
        Func<CancellationToken, Task<bool>>? sessionIsValid,
        Func<CancellationToken, Task>? onHeartbeat,
        TimeSpan refreshInterval,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var observedVersion = listingChanges.CurrentVersion(resource);
        TResponse lastSnapshot;
        byte[] lastSnapshotPayload;
        try
        {
            lastSnapshot = await getSnapshot(cancellationToken);
            lastSnapshotPayload = JsonSerializer.SerializeToUtf8Bytes(lastSnapshot);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug("Listing SSE stream disconnected by the client.");
            yield break;
        }
#pragma warning disable CA1031
        catch (Exception exception)
#pragma warning restore CA1031
        {
            logger.LogError(exception, "Listing SSE stream failed while reading initial {Resource} snapshot.", resource);
            yield break;
        }

        yield return lastSnapshot;

        while (!cancellationToken.IsCancellationRequested)
        {
            var timedOut = false;
            try
            {
                observedVersion = await listingChanges.WaitForChangeAsync(resource, observedVersion, cancellationToken, refreshInterval);
            }
            catch (TimeoutException)
            {
                // Other API instances and gRPC writers do not share this process's notifier.
                // A periodic check converges external writes and writes a keepalive comment when unchanged.
                timedOut = true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug("Listing SSE stream disconnected by the client.");
                yield break;
            }
#pragma warning disable CA1031
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "Listing SSE stream failed while refreshing {Resource}.", resource);
                yield break;
            }

            TResponse nextSnapshot;
            byte[] nextSnapshotPayload;
            try
            {
                if (sessionIsValid is not null && !await sessionIsValid(cancellationToken))
                {
                    logger.LogInformation("Listing SSE stream closed: the session is no longer valid.");
                    yield break;
                }

                nextSnapshot = await getSnapshot(cancellationToken);
                nextSnapshotPayload = JsonSerializer.SerializeToUtf8Bytes(nextSnapshot);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug("Listing SSE stream disconnected by the client.");
                yield break;
            }
#pragma warning disable CA1031
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "Listing SSE stream failed while refreshing {Resource}.", resource);
                yield break;
            }

            if (lastSnapshotPayload.AsSpan().SequenceEqual(nextSnapshotPayload))
            {
                if (timedOut && onHeartbeat is not null)
                {
                    try
                    {
                        await onHeartbeat(cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        logger.LogDebug("Listing SSE stream disconnected by the client.");
                        yield break;
                    }
#pragma warning disable CA1031
                    catch (Exception exception)
#pragma warning restore CA1031
                    {
                        logger.LogError(exception, "Listing SSE stream failed while writing keepalive for {Resource}.", resource);
                        yield break;
                    }
                }

                continue;
            }

            lastSnapshotPayload = nextSnapshotPayload;
            yield return nextSnapshot;
        }
    }
}
