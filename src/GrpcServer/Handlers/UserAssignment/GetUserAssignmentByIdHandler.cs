namespace GrpcServer.Handlers.UserAssignment;

// Dapper Repository Advanced
public sealed class GetUserAssignmentByIdHandler(IUnitOfWork unitOfWork, ILogger<GetUserAssignmentByIdHandler> logger)
    : ICommandHandler<GetUserAssignmentByIdCommand, GetUserAssignmentByIdResult>
{
    public Task<GetUserAssignmentByIdResult> ExecuteAsync(GetUserAssignmentByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.UserAssignment, GetUserAssignmentByIdResult>(
            logger,
            "UserAssignment",
            command.Id,
            static entity => new() { Success = true, Message = "UserAssignment fetched successfully.", UserAssignment = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
