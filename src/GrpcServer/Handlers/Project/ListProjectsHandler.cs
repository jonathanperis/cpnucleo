namespace GrpcServer.Handlers.Project;

// Dapper Repository Advanced
public sealed class ListProjectsHandler(IUnitOfWork unitOfWork, ILogger<ListProjectsHandler> logger)
    : ICommandHandler<ListProjectsCommand, ListProjectsResult>
{
    public Task<ListProjectsResult> ExecuteAsync(ListProjectsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Project, ProjectDto, ListProjectsResult>(
            logger,
            "Projects",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
