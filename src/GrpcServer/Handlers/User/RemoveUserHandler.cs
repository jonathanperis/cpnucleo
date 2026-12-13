namespace GrpcServer.Handlers.User;

// Dapper Repository Advanced
public sealed class RemoveUserHandler(IUnitOfWork unitOfWork, ILogger<RemoveUserHandler> logger)
    : ICommandHandler<RemoveUserCommand, RemoveUserResult>
{
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = Common.Security.UserAdministration.Policy)]
    public Task<RemoveUserResult> ExecuteAsync(RemoveUserCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.User, RemoveUserResult>(
            logger,
            "User",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
