namespace GrpcServer.Handlers.Workflow;

// Dapper Repository Advanced
public sealed class CreateWorkflowHandler(IUnitOfWork unitOfWork, ILogger<CreateWorkflowHandler> logger)
    : ICommandHandler<CreateWorkflowCommand, CreateWorkflowResult>
{
    public Task<CreateWorkflowResult> ExecuteAsync(CreateWorkflowCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "Workflow",
            command.Id,
            () => Domain.Entities.Workflow.Create(command.Name, command.Order, command.Id),
            static entity => new CreateWorkflowResult { Success = true, Message = "Workflow created successfully.", Workflow = entity.MapToDto() },
            static message => new CreateWorkflowResult { Success = false, Message = message },
            cancellationToken);
}
