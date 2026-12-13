namespace WebApi.Endpoints.Project;

/// <summary>
/// Project endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class ProjectGroup : Group
{
    public ProjectGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Projects"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
