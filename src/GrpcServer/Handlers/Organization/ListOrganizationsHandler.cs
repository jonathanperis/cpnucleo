namespace GrpcServer.Handlers.Organization;

// Dapper Repository Advanced
public sealed class ListOrganizationsHandler(IUnitOfWork unitOfWork, ILogger<ListOrganizationsHandler> logger)
    : ICommandHandler<ListOrganizationsCommand, ListOrganizationsResult>
{
    public Task<ListOrganizationsResult> ExecuteAsync(ListOrganizationsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Organization, OrganizationDto, ListOrganizationsResult>(
            logger,
            "Organizations",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
