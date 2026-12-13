namespace GrpcServer.Handlers.UserProject;

// Dapper Repository Advanced
public sealed class ListUserProjectsHandler(IUnitOfWork unitOfWork, ILogger<ListUserProjectsHandler> logger)
    : ICommandHandler<ListUserProjectsCommand, ListUserProjectsResult>
{
    public Task<ListUserProjectsResult> ExecuteAsync(ListUserProjectsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.UserProject, UserProjectDto, ListUserProjectsResult>(
            logger,
            "UserProjects",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
