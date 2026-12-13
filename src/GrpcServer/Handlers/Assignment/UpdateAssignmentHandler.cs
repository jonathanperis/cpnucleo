namespace GrpcServer.Handlers.Assignment;

// Dapper Repository Advanced
public sealed class UpdateAssignmentHandler(IUnitOfWork unitOfWork, ILogger<UpdateAssignmentHandler> logger)
    : ICommandHandler<UpdateAssignmentCommand, UpdateAssignmentResult>
{
    public Task<UpdateAssignmentResult> ExecuteAsync(UpdateAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Assignment, UpdateAssignmentResult>(
            logger,
            "Assignment",
            command.Id,
            entity => Domain.Entities.Assignment.Update(entity, command.Name, command.Description, command.StartDate, command.EndDate, command.AmountHours, command.ProjectId, command.WorkflowId, command.UserId, command.AssignmentTypeId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
