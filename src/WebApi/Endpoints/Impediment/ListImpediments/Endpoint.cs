namespace WebApi.Endpoints.Impediment.ListImpediments;

// EF Core
public class Endpoint(IApplicationDbContext dbContext, ListingChangeNotifier listings) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("/impediments");
        Group<ImpedimentGroup>();

        Summary(s =>
        {
            s.Summary = "Retrieve a paginated list of impediments";
            s.Description = "Fetches impediments based on pagination parameters, maps entities to DTOs, and returns paginated results with metadata (total count, page number, and page size).";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (HttpContext.Request.AcceptsServerSentEvents())
        {
            await Send.ListingStreamAsync(nameof(Domain.Entities.Impediment), ct => BuildResponseAsync(request, ct), listings, Logger, cancellationToken);
            return;
        }

        var response = await BuildResponseAsync(request, cancellationToken);
        await Send.OkAsync(response, cancellationToken);
    }

    private async Task<Response> BuildResponseAsync(Request request, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Fetching all impediments with pagination page {PageNumber}, size {PageSize}", request.Pagination.PageNumber, request.Pagination.PageSize);

        var query = dbContext.Impediments!.AsNoTracking();
        if (request.Pagination.GetSearchPattern() is { } pattern)
            query = query.Where(x => EF.Functions.ILike(x.Name!, pattern, "\\"));
        if (request.Pagination.GetIds() is { Length: > 0 } ids)
            query = query.Where(x => ids.Contains(x.Id));

        query = ApplySorting(query, request.Pagination.SortColumn, request.Pagination.SortOrder);

        var totalCount = await query.CountAsync(cancellationToken);

        var response = await query
            .Skip(request.Pagination.Offset)
            .Take(request.Pagination.PageSize.GetValueOrDefault())
            .ToListAsync(cancellationToken);

        Logger.LogInformation("Fetched {Count} impediment records", response.Count);
        Logger.LogInformation("Mapping entities to DTOs.");

        return new Response
        {
            Result = new PaginatedResult<ImpedimentDto?>
            {
                Data = response.Select(x => x.MapToDto()).ToList(),
                TotalCount = totalCount,
                PageNumber = request.Pagination.PageNumber.GetValueOrDefault(),
                PageSize = request.Pagination.PageSize.GetValueOrDefault()
            }
        };
    }

    private static IQueryable<Domain.Entities.Impediment> ApplySorting(IQueryable<Domain.Entities.Impediment> query, string? sortColumn, string? sortOrder)
    {
        var descending = string.Equals(sortOrder, "DESC", StringComparison.OrdinalIgnoreCase);
        return (sortColumn?.ToLowerInvariant(), descending) switch
        {
            ("name", false) => query.OrderBy(x => x.Name).ThenBy(x => x.Id),
            ("name", true) => query.OrderByDescending(x => x.Name).ThenBy(x => x.Id),
            ("createdat", false) => query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
            ("createdat", true) => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),
            ("updatedat", false) => query.OrderBy(x => x.UpdatedAt).ThenBy(x => x.Id),
            ("updatedat", true) => query.OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id),
            ("active", false) => query.OrderBy(x => x.Active).ThenBy(x => x.Id),
            ("active", true) => query.OrderByDescending(x => x.Active).ThenBy(x => x.Id),
            ("deletedat", false) => query.OrderBy(x => x.DeletedAt).ThenBy(x => x.Id),
            ("deletedat", true) => query.OrderByDescending(x => x.DeletedAt).ThenBy(x => x.Id),
            (_, true) => query.OrderByDescending(x => x.Id),
            _ => query.OrderBy(x => x.Id)
        };
    }
}
