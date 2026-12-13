namespace GrpcServer.Handlers.AssignmentType;

// Dapper Repository Advanced
public sealed class GetAssignmentTypeByIdHandler(IUnitOfWork unitOfWork, ILogger<GetAssignmentTypeByIdHandler> logger)
    : ICommandHandler<GetAssignmentTypeByIdCommand, GetAssignmentTypeByIdResult>
{
    public Task<GetAssignmentTypeByIdResult> ExecuteAsync(GetAssignmentTypeByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.AssignmentType, GetAssignmentTypeByIdResult>(
            logger,
            "AssignmentType",
            command.Id,
            static entity => new() { Success = true, Message = "AssignmentType fetched successfully.", AssignmentType = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
