namespace WebApi.Endpoints.Workflow.CreateWorkflow;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/workflow");
        Group<WorkflowGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Workflow)));

        Summary(s =>
        {
            s.Summary = "Create a new workflow";
            s.Description = "Creates a new workflow record with the given data and custom Id. Validates uniqueness and returns the created workflow's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogInformation("Checking if an workflow entity exists with Id: {WorkflowId}", request.Id);
            var itemExists = await dbContext.Workflows!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("Workflow Id conflict for Id: {WorkflowId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogInformation("Validation passed, proceeding to create new workflow entity.");
        var newItem = Domain.Entities.Workflow.Create(request.Name, request.Order, request.Id);
        Logger.LogInformation("Created new workflow entity with Id: {WorkflowId}", newItem.Id);

        Logger.LogInformation("Adding workflow to repository.");
        await dbContext.Workflows!.AddAsync(newItem, cancellationToken);

        Logger.LogInformation("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.Workflow = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
