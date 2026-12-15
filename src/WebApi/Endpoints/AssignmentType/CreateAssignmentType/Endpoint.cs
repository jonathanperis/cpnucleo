namespace WebApi.Endpoints.AssignmentType.CreateAssignmentType;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/assignmentType");
        Group<AssignmentTypeGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.AssignmentType)));

        Summary(s =>
        {
            s.Summary = "Create a new assignmentType";
            s.Description = "Creates a new assignmentType record with the given data and custom Id. Validates uniqueness and returns the created assignmentType's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogDebug("Checking if an assignmentType entity exists with Id: {AssignmentTypeId}", request.Id);
            var itemExists = await dbContext.AssignmentTypes!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("AssignmentType Id conflict for Id: {AssignmentTypeId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogDebug("Validation passed, proceeding to create new assignmentType entity.");
        var newItem = Domain.Entities.AssignmentType.Create(request.Name, request.Id);
        Logger.LogDebug("Created new assignmentType entity with Id: {AssignmentTypeId}", newItem.Id);

        Logger.LogDebug("Adding assignmentType to repository.");
        await dbContext.AssignmentTypes!.AddAsync(newItem, cancellationToken);

        Logger.LogDebug("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.AssignmentType = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
