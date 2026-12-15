namespace WebApi.Endpoints.Organization.ListOrganizations;

// Dapper Repository Advanced
public class Endpoint(IUnitOfWork unitOfWork, ListingChangeNotifier listings) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("/organizations");
        Group<OrganizationGroup>();

        Summary(s =>
        {
            s.Summary = "Retrieve a paginated list of organizations";
            s.Description = "Fetches organizations based on pagination parameters, maps entities to DTOs, and returns paginated results with metadata (total count, page number, and page size).";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (HttpContext.Request.AcceptsServerSentEvents())
        {
            await Send.ListingStreamAsync(nameof(Domain.Entities.Organization), ct => BuildResponseAsync(request, ct), listings, Logger, cancellationToken);
            return;
        }

        var response = await BuildResponseAsync(request, cancellationToken);
        await Send.OkAsync(response, cancellationToken);
    }

    private async Task<Response> BuildResponseAsync(Request request, CancellationToken cancellationToken)
    {
        Logger.LogDebug("Fetching all organizations with pagination page {PageNumber}, size {PageSize}", request.Pagination.PageNumber, request.Pagination.PageSize);

        var repository = unitOfWork.GetRepository<Domain.Entities.Organization>();
        var response = await repository.GetAllAsync(request.Pagination, cancellationToken);

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Fetched {Count} organization records", response.Data?.Count() ?? 0);
        Logger.LogDebug("Mapping entities to DTOs.");

        Logger.LogDebug("Mapping complete, setting response result.");

        return new Response { Result = response.MapToDto(x => x?.MapToDto()) };
    }
}
