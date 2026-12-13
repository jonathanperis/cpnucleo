namespace WebApi.Endpoints.Workflow;

/// <summary>
/// Workflow endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class WorkflowGroup : Group
{
    public WorkflowGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Workflows"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
