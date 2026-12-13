namespace GrpcServer.Handlers.AssignmentType;

// Dapper Repository Advanced
public sealed class CreateAssignmentTypeHandler(IUnitOfWork unitOfWork, ILogger<CreateAssignmentTypeHandler> logger)
    : ICommandHandler<CreateAssignmentTypeCommand, CreateAssignmentTypeResult>
{
    public Task<CreateAssignmentTypeResult> ExecuteAsync(CreateAssignmentTypeCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "AssignmentType",
            command.Id,
            () => Domain.Entities.AssignmentType.Create(command.Name, command.Id),
            static entity => new CreateAssignmentTypeResult { Success = true, Message = "AssignmentType created successfully.", AssignmentType = entity.MapToDto() },
            static message => new CreateAssignmentTypeResult { Success = false, Message = message },
            cancellationToken);
}
