namespace GrpcServer.Handlers.AssignmentType;

// Dapper Repository Advanced
public sealed class UpdateAssignmentTypeHandler(IUnitOfWork unitOfWork, ILogger<UpdateAssignmentTypeHandler> logger)
    : ICommandHandler<UpdateAssignmentTypeCommand, UpdateAssignmentTypeResult>
{
    public Task<UpdateAssignmentTypeResult> ExecuteAsync(UpdateAssignmentTypeCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.AssignmentType, UpdateAssignmentTypeResult>(
            logger,
            "AssignmentType",
            command.Id,
            entity => Domain.Entities.AssignmentType.Update(entity, command.Name),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
