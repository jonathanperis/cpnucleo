namespace WebApi.Endpoints.Assignment.CreateAssignment;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/assignment");
        Group<AssignmentGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Assignment)));

        Summary(s =>
        {
            s.Summary = "Create a new assignment";
            s.Description = "Creates a new assignment record with the given data and custom Id. Validates uniqueness and returns the created assignment's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogDebug("Checking if an assignment entity exists with Id: {AssignmentId}", request.Id);
            var itemExists = await dbContext.Assignments!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("Assignment Id conflict for Id: {AssignmentId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogDebug("Validation passed, proceeding to create new assignment entity.");
        var newItem = Domain.Entities.Assignment.Create(request.Name,
                                                        request.Description,
                                                        request.StartDate,
                                                        request.EndDate,
                                                        request.AmountHours,
                                                        request.ProjectId,
                                                        request.WorkflowId,
                                                        request.UserId,
                                                        request.AssignmentTypeId,
                                                        request.Id);
        Logger.LogDebug("Created new assignment entity with Id: {AssignmentId}", newItem.Id);

        Logger.LogDebug("Adding assignment to repository.");
        await dbContext.Assignments!.AddAsync(newItem, cancellationToken);

        Logger.LogDebug("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.Assignment = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
