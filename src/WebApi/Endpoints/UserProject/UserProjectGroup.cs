namespace WebApi.Endpoints.UserProject;

/// <summary>
/// User project endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class UserProjectGroup : Group
{
    public UserProjectGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("UserProjects"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
