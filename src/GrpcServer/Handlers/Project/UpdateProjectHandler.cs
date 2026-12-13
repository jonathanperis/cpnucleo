namespace GrpcServer.Handlers.Project;

// Dapper Repository Advanced
public sealed class UpdateProjectHandler(IUnitOfWork unitOfWork, ILogger<UpdateProjectHandler> logger)
    : ICommandHandler<UpdateProjectCommand, UpdateProjectResult>
{
    public Task<UpdateProjectResult> ExecuteAsync(UpdateProjectCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Project, UpdateProjectResult>(
            logger,
            "Project",
            command.Id,
            entity => Domain.Entities.Project.Update(entity, command.Name, command.OrganizationId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken,
            expectedVersion: command.ExpectedVersion,
            conflictMessage: "The project changed. Reload before saving your changes.");
}
