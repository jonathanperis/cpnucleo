namespace GrpcServer.Handlers.UserAssignment;

// Dapper Repository Advanced
public sealed class CreateUserAssignmentHandler(IUnitOfWork unitOfWork, ILogger<CreateUserAssignmentHandler> logger)
    : ICommandHandler<CreateUserAssignmentCommand, CreateUserAssignmentResult>
{
    public Task<CreateUserAssignmentResult> ExecuteAsync(CreateUserAssignmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "UserAssignment",
            command.Id,
            () => Domain.Entities.UserAssignment.Create(command.UserId, command.AssignmentId, command.Id),
            static entity => new CreateUserAssignmentResult { Success = true, Message = "UserAssignment created successfully.", UserAssignment = entity.MapToDto() },
            static message => new CreateUserAssignmentResult { Success = false, Message = message },
            cancellationToken);
}
