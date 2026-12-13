namespace GrpcServer.Handlers.AssignmentImpediment;

// Dapper Repository Advanced
public sealed class ListAssignmentImpedimentsHandler(IUnitOfWork unitOfWork, ILogger<ListAssignmentImpedimentsHandler> logger)
    : ICommandHandler<ListAssignmentImpedimentsCommand, ListAssignmentImpedimentsResult>
{
    public Task<ListAssignmentImpedimentsResult> ExecuteAsync(ListAssignmentImpedimentsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.AssignmentImpediment, AssignmentImpedimentDto, ListAssignmentImpedimentsResult>(
            logger,
            "AssignmentImpediments",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
