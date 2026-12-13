namespace GrpcServer.Handlers.UserProject;

// Dapper Repository Advanced
public sealed class CreateUserProjectHandler(IUnitOfWork unitOfWork, ILogger<CreateUserProjectHandler> logger)
    : ICommandHandler<CreateUserProjectCommand, CreateUserProjectResult>
{
    public Task<CreateUserProjectResult> ExecuteAsync(CreateUserProjectCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "UserProject",
            command.Id,
            () => Domain.Entities.UserProject.Create(command.UserId, command.ProjectId, command.Id),
            static entity => new CreateUserProjectResult { Success = true, Message = "UserProject created successfully.", UserProject = entity.MapToDto() },
            static message => new CreateUserProjectResult { Success = false, Message = message },
            cancellationToken);
}
