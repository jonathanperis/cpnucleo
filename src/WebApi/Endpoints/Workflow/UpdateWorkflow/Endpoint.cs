namespace WebApi.Endpoints.Workflow.UpdateWorkflow;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Patch("/workflow");
        Group<WorkflowGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Workflow)));

        Summary(s =>
        {
            s.Summary = "Update an existing workflow";
            s.Description = "Updates the workflow identified by the provided Id with new given data. Validates existence and returns whether the update was successful.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Checking if an workflow entity exists with Id: {WorkflowId}", request.Id);
        var item = await dbContext.Workflows!.FindAsync([request.Id], cancellationToken: cancellationToken);

        if (item is null)
        {
            await Send.NotFoundEnvelopeAsync(cancellationToken);
            return;
        }

        Logger.LogInformation("Updating workflow entity with Id: {WorkflowId}", request.Id);
        Domain.Entities.Workflow.Update(item, request.Name, request.Order);

        Logger.LogInformation("Updating entity in repository.");
        Response.Success = await dbContext.SaveChangesAsync(cancellationToken);

        Logger.LogInformation("Update result: {Success}", Response.Success);

        await Send.OkAsync(Response, cancellationToken);
    }
}
