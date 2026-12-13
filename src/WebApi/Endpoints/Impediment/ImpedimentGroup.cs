namespace WebApi.Endpoints.Impediment;

/// <summary>
/// Impediment endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class ImpedimentGroup : Group
{
    public ImpedimentGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Impediments"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
