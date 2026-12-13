namespace GrpcServer.Handlers.Assignment;

// Dapper Repository Advanced
public sealed class GetAssignmentByIdHandler(IUnitOfWork unitOfWork, ILogger<GetAssignmentByIdHandler> logger)
    : ICommandHandler<GetAssignmentByIdCommand, GetAssignmentByIdResult>
{
    public Task<GetAssignmentByIdResult> ExecuteAsync(GetAssignmentByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Assignment, GetAssignmentByIdResult>(
            logger,
            "Assignment",
            command.Id,
            static entity => new() { Success = true, Message = "Assignment fetched successfully.", Assignment = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
