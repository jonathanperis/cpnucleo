namespace GrpcServer.Handlers.Project;

// Dapper Repository Advanced
public sealed class GetProjectByIdHandler(IUnitOfWork unitOfWork, ILogger<GetProjectByIdHandler> logger)
    : ICommandHandler<GetProjectByIdCommand, GetProjectByIdResult>
{
    public Task<GetProjectByIdResult> ExecuteAsync(GetProjectByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Project, GetProjectByIdResult>(
            logger,
            "Project",
            command.Id,
            static entity => new() { Success = true, Message = "Project fetched successfully.", Project = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
