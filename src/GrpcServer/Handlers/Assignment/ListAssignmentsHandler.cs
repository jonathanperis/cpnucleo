namespace GrpcServer.Handlers.Assignment;

// Dapper Repository Advanced
public sealed class ListAssignmentsHandler(IUnitOfWork unitOfWork, ILogger<ListAssignmentsHandler> logger)
    : ICommandHandler<ListAssignmentsCommand, ListAssignmentsResult>
{
    public Task<ListAssignmentsResult> ExecuteAsync(ListAssignmentsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Assignment, AssignmentDto, ListAssignmentsResult>(
            logger,
            "Assignments",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
