namespace WebApi.Endpoints.Account;

/// <summary>
/// Self-service account endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class AccountGroup : Group
{
    public AccountGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Account"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
