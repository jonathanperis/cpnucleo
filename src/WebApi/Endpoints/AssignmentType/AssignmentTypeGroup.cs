namespace WebApi.Endpoints.AssignmentType;

/// <summary>
/// Assignment type endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class AssignmentTypeGroup : Group
{
    public AssignmentTypeGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("AssignmentTypes"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
