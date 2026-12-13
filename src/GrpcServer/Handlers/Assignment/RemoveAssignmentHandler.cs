namespace GrpcServer.Handlers.Assignment;

// Dapper Repository Advanced
public sealed class RemoveAssignmentHandler(IUnitOfWork unitOfWork, ILogger<RemoveAssignmentHandler> logger)
    : ICommandHandler<RemoveAssignmentCommand, RemoveAssignmentResult>
{
    public Task<RemoveAssignmentResult> ExecuteAsync(RemoveAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Assignment, RemoveAssignmentResult>(
            logger,
            "Assignment",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
