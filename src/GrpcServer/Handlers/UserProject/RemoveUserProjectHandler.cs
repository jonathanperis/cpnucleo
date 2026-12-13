namespace GrpcServer.Handlers.UserProject;

// Dapper Repository Advanced
public sealed class RemoveUserProjectHandler(IUnitOfWork unitOfWork, ILogger<RemoveUserProjectHandler> logger)
    : ICommandHandler<RemoveUserProjectCommand, RemoveUserProjectResult>
{
    public Task<RemoveUserProjectResult> ExecuteAsync(RemoveUserProjectCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.UserProject, RemoveUserProjectResult>(
            logger,
            "UserProject",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
