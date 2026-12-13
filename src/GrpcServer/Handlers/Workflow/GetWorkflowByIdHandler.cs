namespace GrpcServer.Handlers.Workflow;

// Dapper Repository Advanced
public sealed class GetWorkflowByIdHandler(IUnitOfWork unitOfWork, ILogger<GetWorkflowByIdHandler> logger)
    : ICommandHandler<GetWorkflowByIdCommand, GetWorkflowByIdResult>
{
    public Task<GetWorkflowByIdResult> ExecuteAsync(GetWorkflowByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Workflow, GetWorkflowByIdResult>(
            logger,
            "Workflow",
            command.Id,
            static entity => new() { Success = true, Message = "Workflow fetched successfully.", Workflow = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
