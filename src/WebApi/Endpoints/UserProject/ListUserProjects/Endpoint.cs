namespace WebApi.Endpoints.UserProject.ListUserProjects;

// Dapper Repository Advanced
public class Endpoint(IUnitOfWork unitOfWork, ListingChangeNotifier listings) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("/userProjects");
        Group<UserProjectGroup>();

        Summary(s =>
        {
            s.Summary = "Retrieve a paginated list of userProjects";
            s.Description = "Fetches userProjects based on pagination parameters, maps entities to DTOs, and returns paginated results with metadata (total count, page number, and page size).";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (HttpContext.Request.AcceptsServerSentEvents())
        {
            await Send.ListingStreamAsync(nameof(Domain.Entities.UserProject), ct => BuildResponseAsync(request, ct), listings, Logger, cancellationToken);
            return;
        }

        var response = await BuildResponseAsync(request, cancellationToken);
        await Send.OkAsync(response, cancellationToken);
    }

    private async Task<Response> BuildResponseAsync(Request request, CancellationToken cancellationToken)
    {
        Logger.LogDebug("Fetching all userProjects with pagination page {PageNumber}, size {PageSize}", request.Pagination.PageNumber, request.Pagination.PageSize);

        var repository = unitOfWork.GetRepository<Domain.Entities.UserProject>();
        var response = await repository.GetAllAsync(request.Pagination, cancellationToken);

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Fetched {Count} userProject records", response.Data?.Count() ?? 0);
        Logger.LogDebug("Mapping entities to DTOs.");

        Logger.LogDebug("Mapping complete, setting response result.");

        return new Response { Result = response.MapToDto(x => x?.MapToDto()) };
    }
}
