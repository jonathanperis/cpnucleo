namespace GrpcServer.Handlers.Workflow;

// Dapper Repository Advanced
public sealed class RemoveWorkflowHandler(IUnitOfWork unitOfWork, ILogger<RemoveWorkflowHandler> logger)
    : ICommandHandler<RemoveWorkflowCommand, RemoveWorkflowResult>
{
    public Task<RemoveWorkflowResult> ExecuteAsync(RemoveWorkflowCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Workflow, RemoveWorkflowResult>(
            logger,
            "Workflow",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
