namespace WebApi.Endpoints.Assignment;

/// <summary>
/// Assignment endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class AssignmentGroup : Group
{
    public AssignmentGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Assignments"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
