namespace WebApi.Endpoints.Organization;

/// <summary>
/// Organization endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class OrganizationGroup : Group
{
    public OrganizationGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Organizations"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
