namespace WebApi.Common.Services;

/// <summary>
/// Endpoint metadata declaring which resource listing streams should be notified on a successful write.
/// </summary>
internal sealed record ListingChangesMetadata(params string[] Resources);

/// <summary>
/// Stateless singleton post-processor attached to WebApi resource groups so successful write endpoints
/// emit live listing notifications without injecting <see cref="ListingChangeNotifier"/> into every handler.
/// </summary>
internal sealed class ListingNotificationPostProcessor(ListingChangeNotifier listings) : IGlobalPostProcessor
{
    public Task PostProcessAsync(IPostProcessorContext ctx, CancellationToken ct)
    {
        if (ctx.HasExceptionOccurred || ctx.HttpContext.Response.StatusCode is < 200 or >= 300)
            return Task.CompletedTask;

        if (ctx.Response is IWriteOutcome { Success: false })
            return Task.CompletedTask;

        var metadata = ctx.HttpContext.GetEndpoint()?.Metadata.GetMetadata<ListingChangesMetadata>();
        if (metadata is { Resources.Length: > 0 })
            listings.NotifyChanged(metadata.Resources);

        return Task.CompletedTask;
    }
}

internal static class ListingMetadataExtensions
{
    extension(RouteHandlerBuilder builder)
    {
        internal RouteHandlerBuilder NotifyListings(params string[] resources) =>
            builder.WithMetadata(new ListingChangesMetadata(resources));
    }
}
