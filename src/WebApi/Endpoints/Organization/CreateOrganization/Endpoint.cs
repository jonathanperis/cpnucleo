namespace WebApi.Endpoints.Organization.CreateOrganization;

// Dapper Repository Advanced
public class Endpoint(IUnitOfWork unitOfWork) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/organization");
        Group<OrganizationGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Organization)));

        Summary(s =>
        {
            s.Summary = "Create a new organization";
            s.Description = "Creates a new organization record with the given data and custom Id. Validates uniqueness and returns the created organization's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.GetRepository<Domain.Entities.Organization>();
        if (request.Id != Guid.Empty)
        {
            Logger.LogInformation("Checking if an organization entity exists with Id: {OrganizationId}", request.Id);
            var itemExists = await repository.ExistsAsync(request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("Organization Id conflict for Id: {OrganizationId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogInformation("Validation passed, proceeding to create new organization entity.");
        var newItem = Domain.Entities.Organization.Create(request.Name, request.Description, request.Id);
        Logger.LogInformation("Created new organization entity with Id: {OrganizationId}", newItem.Id);

        Logger.LogInformation("Beginning transaction.");
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            Logger.LogInformation("Adding organization to repository.");
            await repository.AddAsync(newItem, cancellationToken);

            Logger.LogInformation("Committing transaction.");
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }

        Response.Organization = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
