namespace GrpcServer.Handlers.Organization;

// Dapper Repository Advanced
public sealed class CreateOrganizationHandler(IUnitOfWork unitOfWork, ILogger<CreateOrganizationHandler> logger)
    : ICommandHandler<CreateOrganizationCommand, CreateOrganizationResult>
{
    public Task<CreateOrganizationResult> ExecuteAsync(CreateOrganizationCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "Organization",
            command.Id,
            () => Domain.Entities.Organization.Create(command.Name, command.Description, command.Id),
            static entity => new CreateOrganizationResult { Success = true, Message = "Organization created successfully.", Organization = entity.MapToDto() },
            static message => new CreateOrganizationResult { Success = false, Message = message },
            cancellationToken);
}
