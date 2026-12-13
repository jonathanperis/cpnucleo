namespace WebApi.Endpoints.Organization.UpdateOrganization;

// Dapper Repository Advanced
public class Endpoint(IUnitOfWork unitOfWork) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Patch("/organization");
        Group<OrganizationGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Organization)));

        Summary(s =>
        {
            s.Summary = "Update an existing organization";
            s.Description = "Updates the organization identified by the provided Id with given data. Validates existence and returns whether the update was successful.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Checking if an organization entity exists with Id: {OrganizationId}", request.Id);
        var repository = unitOfWork.GetRepository<Domain.Entities.Organization>();
        var item = await repository.GetByIdAsync(request.Id, cancellationToken);

        if (item is null)
        {
            await Send.NotFoundEnvelopeAsync(cancellationToken);
            return;
        }

        Logger.LogInformation("Updating organization entity with Id: {OrganizationId}", request.Id);
        Domain.Entities.Organization.Update(item, request.Name, request.Description);

        Logger.LogInformation("Beginning transaction.");
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            Logger.LogInformation("Updating entity in repository.");
            Response.Success = await repository.UpdateAsync(item, cancellationToken);

            Logger.LogInformation("Update result: {Success}", Response.Success);
            if (!Response.Success)
            {
                await unitOfWork.RollbackAsync(CancellationToken.None);
                await Send.NotFoundEnvelopeAsync(cancellationToken);
                return;
            }

            Logger.LogInformation("Committing transaction.");
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }

        await Send.OkAsync(Response, cancellationToken);
    }
}
