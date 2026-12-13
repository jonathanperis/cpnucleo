namespace GrpcServer.Handlers.UserAssignment;

// Dapper Repository Advanced
public sealed class UpdateUserAssignmentHandler(IUnitOfWork unitOfWork, ILogger<UpdateUserAssignmentHandler> logger)
    : ICommandHandler<UpdateUserAssignmentCommand, UpdateUserAssignmentResult>
{
    public Task<UpdateUserAssignmentResult> ExecuteAsync(UpdateUserAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.UserAssignment, UpdateUserAssignmentResult>(
            logger,
            "UserAssignment",
            command.Id,
            entity => Domain.Entities.UserAssignment.Update(entity, command.UserId, command.AssignmentId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
