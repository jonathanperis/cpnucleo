namespace GrpcServer.Handlers.Project;

// Dapper Repository Advanced
public sealed class RemoveProjectHandler(IUnitOfWork unitOfWork, ILogger<RemoveProjectHandler> logger)
    : ICommandHandler<RemoveProjectCommand, RemoveProjectResult>
{
    public Task<RemoveProjectResult> ExecuteAsync(RemoveProjectCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Project, RemoveProjectResult>(
            logger,
            "Project",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
