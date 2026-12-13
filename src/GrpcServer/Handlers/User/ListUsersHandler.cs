namespace GrpcServer.Handlers.User;

// Dapper Repository Advanced
public sealed class ListUsersHandler(IUnitOfWork unitOfWork, ILogger<ListUsersHandler> logger)
    : ICommandHandler<ListUsersCommand, ListUsersResult>
{
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = Common.Security.UserAdministration.Policy)]
    public Task<ListUsersResult> ExecuteAsync(ListUsersCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.User, UserDto, ListUsersResult>(
            logger,
            "Users",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
