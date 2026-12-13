namespace WebApi.Endpoints.AssignmentImpediment;

/// <summary>
/// Assignment impediment endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class AssignmentImpedimentGroup : Group
{
    public AssignmentImpedimentGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("AssignmentImpediments"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
