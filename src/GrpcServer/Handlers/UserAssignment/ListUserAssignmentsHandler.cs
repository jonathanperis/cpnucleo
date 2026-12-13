namespace GrpcServer.Handlers.UserAssignment;

// Dapper Repository Advanced
public sealed class ListUserAssignmentsHandler(IUnitOfWork unitOfWork, ILogger<ListUserAssignmentsHandler> logger)
    : ICommandHandler<ListUserAssignmentsCommand, ListUserAssignmentsResult>
{
    public Task<ListUserAssignmentsResult> ExecuteAsync(ListUserAssignmentsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.UserAssignment, UserAssignmentDto, ListUserAssignmentsResult>(
            logger,
            "UserAssignments",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
