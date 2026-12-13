namespace GrpcServer.Handlers.User;

// Dapper Repository Advanced
public sealed class GetUserByIdHandler(IUnitOfWork unitOfWork, ILogger<GetUserByIdHandler> logger)
    : ICommandHandler<GetUserByIdCommand, GetUserByIdResult>
{
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = Common.Security.UserAdministration.Policy)]
    public Task<GetUserByIdResult> ExecuteAsync(GetUserByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.User, GetUserByIdResult>(
            logger,
            "User",
            command.Id,
            static entity => new() { Success = true, Message = "User fetched successfully.", User = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
