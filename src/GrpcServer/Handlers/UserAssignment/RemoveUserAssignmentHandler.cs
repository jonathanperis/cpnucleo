namespace GrpcServer.Handlers.UserAssignment;

// Dapper Repository Advanced
public sealed class RemoveUserAssignmentHandler(IUnitOfWork unitOfWork, ILogger<RemoveUserAssignmentHandler> logger)
    : ICommandHandler<RemoveUserAssignmentCommand, RemoveUserAssignmentResult>
{
    public Task<RemoveUserAssignmentResult> ExecuteAsync(RemoveUserAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.UserAssignment, RemoveUserAssignmentResult>(
            logger,
            "UserAssignment",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
