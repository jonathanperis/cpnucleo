namespace GrpcServer.Handlers.UserProject;

// Dapper Repository Advanced
public sealed class GetUserProjectByIdHandler(IUnitOfWork unitOfWork, ILogger<GetUserProjectByIdHandler> logger)
    : ICommandHandler<GetUserProjectByIdCommand, GetUserProjectByIdResult>
{
    public Task<GetUserProjectByIdResult> ExecuteAsync(GetUserProjectByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.UserProject, GetUserProjectByIdResult>(
            logger,
            "UserProject",
            command.Id,
            static entity => new() { Success = true, Message = "UserProject fetched successfully.", UserProject = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
