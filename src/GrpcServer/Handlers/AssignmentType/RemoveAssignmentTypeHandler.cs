namespace GrpcServer.Handlers.AssignmentType;

// Dapper Repository Advanced
public sealed class RemoveAssignmentTypeHandler(IUnitOfWork unitOfWork, ILogger<RemoveAssignmentTypeHandler> logger)
    : ICommandHandler<RemoveAssignmentTypeCommand, RemoveAssignmentTypeResult>
{
    public Task<RemoveAssignmentTypeResult> ExecuteAsync(RemoveAssignmentTypeCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.AssignmentType, RemoveAssignmentTypeResult>(
            logger,
            "AssignmentType",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
