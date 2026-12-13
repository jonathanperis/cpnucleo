namespace GrpcServer.Handlers.UserProject;

// Dapper Repository Advanced
public sealed class UpdateUserProjectHandler(IUnitOfWork unitOfWork, ILogger<UpdateUserProjectHandler> logger)
    : ICommandHandler<UpdateUserProjectCommand, UpdateUserProjectResult>
{
    public Task<UpdateUserProjectResult> ExecuteAsync(UpdateUserProjectCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.UserProject, UpdateUserProjectResult>(
            logger,
            "UserProject",
            command.Id,
            entity => Domain.Entities.UserProject.Update(entity, command.UserId, command.ProjectId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
