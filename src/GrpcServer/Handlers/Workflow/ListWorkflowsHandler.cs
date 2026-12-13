namespace GrpcServer.Handlers.Workflow;

// Dapper Repository Advanced
public sealed class ListWorkflowsHandler(IUnitOfWork unitOfWork, ILogger<ListWorkflowsHandler> logger)
    : ICommandHandler<ListWorkflowsCommand, ListWorkflowsResult>
{
    public Task<ListWorkflowsResult> ExecuteAsync(ListWorkflowsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Workflow, WorkflowDto, ListWorkflowsResult>(
            logger,
            "Workflows",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
