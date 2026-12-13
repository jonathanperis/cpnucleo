namespace GrpcServer.Handlers.AssignmentType;

// Dapper Repository Advanced
public sealed class ListAssignmentTypesHandler(IUnitOfWork unitOfWork, ILogger<ListAssignmentTypesHandler> logger)
    : ICommandHandler<ListAssignmentTypesCommand, ListAssignmentTypesResult>
{
    public Task<ListAssignmentTypesResult> ExecuteAsync(ListAssignmentTypesCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.AssignmentType, AssignmentTypeDto, ListAssignmentTypesResult>(
            logger,
            "AssignmentTypes",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
