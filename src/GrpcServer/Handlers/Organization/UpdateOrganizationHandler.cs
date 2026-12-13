namespace GrpcServer.Handlers.Organization;

// Dapper Repository Advanced
public sealed class UpdateOrganizationHandler(IUnitOfWork unitOfWork, ILogger<UpdateOrganizationHandler> logger)
    : ICommandHandler<UpdateOrganizationCommand, UpdateOrganizationResult>
{
    public Task<UpdateOrganizationResult> ExecuteAsync(UpdateOrganizationCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Organization, UpdateOrganizationResult>(
            logger,
            "Organization",
            command.Id,
            entity => Domain.Entities.Organization.Update(entity, command.Name, command.Description),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
