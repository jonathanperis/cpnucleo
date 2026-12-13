namespace WebApi.Endpoints.UserProject.CreateUserProject;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/userProject");
        Group<UserProjectGroup>();
        Description(x => x.NotifyListings(
            nameof(Domain.Entities.UserProject),
            nameof(Domain.Entities.Project),
            nameof(Domain.Entities.Assignment),
            nameof(Domain.Entities.Appointment),
            nameof(Domain.Entities.AssignmentImpediment),
            nameof(Domain.Entities.UserAssignment)));

        Summary(s =>
        {
            s.Summary = "Create a new userProject";
            s.Description = "Creates a new userProject record with the given data and custom Id. Validates uniqueness and returns the created userProject's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogInformation("Checking if an userProject entity exists with Id: {UserProjectId}", request.Id);
            var itemExists = await dbContext.UserProjects!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("UserProject Id conflict for Id: {UserProjectId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogInformation("Validation passed, proceeding to create new userProject entity.");
        var newItem = Domain.Entities.UserProject.Create(request.UserId, request.ProjectId, request.Id);
        Logger.LogInformation("Created new userProject entity with Id: {UserProjectId}", newItem.Id);

        Logger.LogInformation("Adding userProject to repository.");
        await dbContext.UserProjects!.AddAsync(newItem, cancellationToken);

        Logger.LogInformation("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.UserProject = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
