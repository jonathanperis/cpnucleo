namespace GrpcServer.Handlers.Organization;

// Dapper Repository Advanced
public sealed class RemoveOrganizationHandler(IUnitOfWork unitOfWork, ILogger<RemoveOrganizationHandler> logger)
    : ICommandHandler<RemoveOrganizationCommand, RemoveOrganizationResult>
{
    public Task<RemoveOrganizationResult> ExecuteAsync(RemoveOrganizationCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Organization, RemoveOrganizationResult>(
            logger,
            "Organization",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
