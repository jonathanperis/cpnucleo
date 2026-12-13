namespace GrpcServer.Common.Handlers;

/// <summary>
/// Shared transactional CRUD, pagination-mapping, and conflict-handling helpers for the 55 gRPC
/// command handlers, keeping per-entity handlers declarative while preserving <see cref="IUnitOfWork"/>
/// and <see cref="Domain.Repositories.IRepository{T}"/> boundaries.
/// </summary>
internal static class CrudHandlerHelpers
{
    public const string IdInUseMessage = "this Id is already in use!";

    public static async Task<TResult> ExecuteInTransactionAsync<TResult>(
        this IUnitOfWork unitOfWork,
        Func<CancellationToken, Task<(bool ShouldCommit, TResult Result)>> action,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var (shouldCommit, result) = await action(cancellationToken);
            if (shouldCommit)
            {
                await unitOfWork.CommitAsync(cancellationToken);
            }
            else
            {
                await unitOfWork.RollbackAsync(CancellationToken.None);
            }

            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public static Task<TResult> CreateAsync<TEntity, TResult>(
        this IUnitOfWork unitOfWork,
        ILogger logger,
        string entityName,
        Guid requestedId,
        Func<TEntity> createEntity,
        Func<TEntity, TResult> onCreated,
        Func<string, TResult> onIdConflict,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        // Enforce domain invariants before probing storage or starting a transaction.
        var newItem = createEntity();

        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var repository = unitOfWork.GetRepository<TEntity>();
            if (requestedId != Guid.Empty && await repository.ExistsAsync(requestedId, ct))
            {
                logger.LogWarning("{Entity} Id conflict for Id: {EntityId}", entityName, requestedId);
                return (false, onIdConflict(IdInUseMessage));
            }

            await repository.AddAsync(newItem, ct);
            // Map directly from the newly created entity rather than re-querying after commit.
            return (true, onCreated(newItem));
        }, cancellationToken);
    }

    public static async Task<TResult> GetByIdAsync<TEntity, TResult>(
        this IUnitOfWork unitOfWork,
        ILogger logger,
        string entityName,
        Guid id,
        Func<TEntity, TResult> onFound,
        Func<string, TResult> onNotFound,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        logger.LogInformation("Fetching {Entity} entity with Id: {EntityId}", entityName, id);
        var repository = unitOfWork.GetRepository<TEntity>();
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
        {
            logger.LogWarning("{Entity} not found with Id: {EntityId}", entityName, id);
            return onNotFound($"{entityName} not found.");
        }

        return onFound(item);
    }

    public static async Task<TResult> ListAsync<TEntity, TDto, TResult>(
        this IUnitOfWork unitOfWork,
        ILogger logger,
        string pluralName,
        PaginationParams? requestedPagination,
        Func<TEntity, TDto> mapToDto,
        Func<PaginatedResult<TDto?>, string, TResult> onListed,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var pagination = PaginationParams.Require(requestedPagination, typeof(TEntity));
        logger.LogInformation("Fetching all {Entities} with pagination page {PageNumber}, size {PageSize}",
            pluralName, pagination.PageNumber, pagination.PageSize);

        var repository = unitOfWork.GetRepository<TEntity>();
        var response = await repository.GetAllAsync(pagination, cancellationToken);

        return onListed(MapToPaginatedDto(response, mapToDto), $"{pluralName} listed successfully.");
    }

    public static Task<TResult> RemoveAsync<TEntity, TResult>(
        this IUnitOfWork unitOfWork,
        ILogger logger,
        string entityName,
        IReadOnlyCollection<Guid>? ids,
        Func<string, TResult> onRemoved,
        Func<string, TResult> onNotFound,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var distinctIds = BatchIds.Normalize(ids ?? []);

        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            logger.LogInformation("Removing {Count} {Entity} entities atomically.", distinctIds.Length, entityName);
            var repository = unitOfWork.GetRepository<TEntity>();
            var success = await repository.RemoveManyAsync(distinctIds, ct);
            if (!success)
            {
                logger.LogWarning("At least one {Entity} to remove was not found; rolling back.", entityName);
                return (false, onNotFound($"{entityName} not found."));
            }

            return (true, onRemoved($"{entityName} removed successfully."));
        }, cancellationToken);
    }

    public static Task<TResult> UpdateAsync<TEntity, TResult>(
        this IUnitOfWork unitOfWork,
        ILogger logger,
        string entityName,
        Guid id,
        Action<TEntity> applyChanges,
        Func<bool, string, TResult> createResult,
        CancellationToken cancellationToken,
        DateTime? expectedVersion = null,
        string? conflictMessage = null)
        where TEntity : BaseEntity
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            logger.LogInformation("Checking if a {Entity} entity exists with Id: {EntityId}", entityName, id);
            var repository = unitOfWork.GetRepository<TEntity>();
            var item = await repository.GetByIdAsync(id, ct);
            if (item is null)
            {
                logger.LogWarning("{Entity} not found with Id: {EntityId}", entityName, id);
                return (false, createResult(false, $"{entityName} not found."));
            }

            logger.LogInformation("Updating {Entity} entity with Id: {EntityId}", entityName, id);
            applyChanges(item);

            if (expectedVersion is { } version)
            {
                var outcome = await repository.UpdateIfVersionAsync(item, version, ct);
                return outcome switch
                {
                    Domain.Repositories.UpdateOutcome.Updated => (true, createResult(true, $"{entityName} updated successfully.")),
                    Domain.Repositories.UpdateOutcome.VersionConflict => (false, createResult(false, conflictMessage ?? $"The {entityName.ToLowerInvariant()} changed. Reload before saving your changes.")),
                    _ => (false, createResult(false, $"{entityName} not found."))
                };
            }

            var updated = await repository.UpdateAsync(item, ct);
            return updated
                ? (true, createResult(true, $"{entityName} updated successfully."))
                : (false, createResult(false, $"{entityName} not found."));
        }, cancellationToken);
    }

    public static PaginatedResult<TDto?> MapToPaginatedDto<TEntity, TDto>(
        PaginatedResult<TEntity?> result,
        Func<TEntity, TDto> mapToDto) =>
        new()
        {
            Data = result.Data?.Select(x => x is null ? default : mapToDto(x)).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
}
