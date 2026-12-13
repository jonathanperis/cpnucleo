namespace WebApi.Endpoints.UserAssignment.CreateUserAssignment;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/userAssignment");
        Group<UserAssignmentGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.UserAssignment)));

        Summary(s =>
        {
            s.Summary = "Create a new userAssignment";
            s.Description = "Creates a new userAssignment record with the given data and custom Id. Validates uniqueness and returns the created userAssignment's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogInformation("Checking if an userAssignment entity exists with Id: {UserAssignmentId}", request.Id);
            var itemExists = await dbContext.UserAssignments!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("UserAssignment Id conflict for Id: {UserAssignmentId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogInformation("Validation passed, proceeding to create new userAssignment entity.");
        var newItem = Domain.Entities.UserAssignment.Create(request.UserId, request.AssignmentId, request.Id);
        Logger.LogInformation("Created new userAssignment entity with Id: {UserAssignmentId}", newItem.Id);

        Logger.LogInformation("Adding userAssignment to repository.");
        await dbContext.UserAssignments!.AddAsync(newItem, cancellationToken);

        Logger.LogInformation("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.UserAssignment = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
