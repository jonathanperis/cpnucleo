namespace GrpcServer.Handlers.Workflow;

// Dapper Repository Advanced
public sealed class UpdateWorkflowHandler(IUnitOfWork unitOfWork, ILogger<UpdateWorkflowHandler> logger)
    : ICommandHandler<UpdateWorkflowCommand, UpdateWorkflowResult>
{
    public Task<UpdateWorkflowResult> ExecuteAsync(UpdateWorkflowCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Workflow, UpdateWorkflowResult>(
            logger,
            "Workflow",
            command.Id,
            entity => Domain.Entities.Workflow.Update(entity, command.Name, command.Order),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
