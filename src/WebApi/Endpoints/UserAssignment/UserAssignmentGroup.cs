namespace WebApi.Endpoints.UserAssignment;

/// <summary>
/// User assignment endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class UserAssignmentGroup : Group
{
    public UserAssignmentGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("UserAssignments"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
