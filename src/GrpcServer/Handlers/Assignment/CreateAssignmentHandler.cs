namespace GrpcServer.Handlers.Assignment;

// Dapper Repository Advanced
public sealed class CreateAssignmentHandler(IUnitOfWork unitOfWork, ILogger<CreateAssignmentHandler> logger)
    : ICommandHandler<CreateAssignmentCommand, CreateAssignmentResult>
{
    public Task<CreateAssignmentResult> ExecuteAsync(CreateAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "Assignment",
            command.Id,
            () => Domain.Entities.Assignment.Create(command.Name, command.Description, command.StartDate, command.EndDate, command.AmountHours, command.ProjectId, command.WorkflowId, command.UserId, command.AssignmentTypeId, command.Id),
            static entity => new CreateAssignmentResult { Success = true, Message = "Assignment created successfully.", Assignment = entity.MapToDto() },
            static message => new CreateAssignmentResult { Success = false, Message = message },
            cancellationToken);
}
