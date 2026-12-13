namespace GrpcServer.Handlers.Organization;

// Dapper Repository Advanced
public sealed class GetOrganizationByIdHandler(IUnitOfWork unitOfWork, ILogger<GetOrganizationByIdHandler> logger)
    : ICommandHandler<GetOrganizationByIdCommand, GetOrganizationByIdResult>
{
    public Task<GetOrganizationByIdResult> ExecuteAsync(GetOrganizationByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Organization, GetOrganizationByIdResult>(
            logger,
            "Organization",
            command.Id,
            static entity => new() { Success = true, Message = "Organization fetched successfully.", Organization = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
