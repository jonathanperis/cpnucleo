namespace Infrastructure.Repositories;

/// <summary>
/// Generic Dapper repository ("Dapper Repository Advanced"). Reads are restricted to rows the
/// current user may see (<see cref="AccessSql"/>), writes are authorized by <see cref="IAccessGuard"/>,
/// and updates never touch identity or soft-delete columns, so an update racing a removal cannot
/// bring the removed row back.
/// </summary>
public class DapperRepository<T>(
    NpgsqlConnection connection,
    Func<NpgsqlTransaction?> transaction,
    string tableName,
    ICurrentUser currentUser,
    IAccessGuard accessGuard) : IRepository<T>
    where T : BaseEntity
{
    private const string PrimaryKey = "Id";

    // Identity and lifecycle columns are written by INSERT and soft-delete statements only.
    private static readonly HashSet<string> ImmutableColumns = new(StringComparer.OrdinalIgnoreCase)
        { "Id", "CreatedAt", "Active", "DeletedAt" };

    // Credential columns are never exposed as sort keys.
    private static readonly HashSet<string> UnsortableColumns = new(StringComparer.OrdinalIgnoreCase)
        { "Password", "Salt" };

    // Cache reflection results to avoid repeated GetProperties calls
    private static readonly Lazy<PropertyInfo[]> CachedProperties = new(() =>
        typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance));

    private static readonly Lazy<Dictionary<string, string>> CachedPropertyNames = new(() =>
        CachedProperties.Value.Where(IsColumnProperty).ToDictionary(p => p.Name, p => p.Name, StringComparer.OrdinalIgnoreCase));

    private static readonly string FullAccessVisibility = AccessSql.ReadPredicate(typeof(T), hasFullAccess: true);
    private static readonly string MemberVisibility = AccessSql.ReadPredicate(typeof(T), hasFullAccess: false);
    private static readonly ConcurrentDictionary<string, string> MemberRestorePredicates = new(StringComparer.Ordinal);
    private static readonly string SearchClause = BuildSearchClause();

    private string Visibility => currentUser.HasFullAccess ? FullAccessVisibility : MemberVisibility;

    private string RestoreVisibility => currentUser.HasFullAccess
        ? string.Empty
        : MemberRestorePredicates.GetOrAdd(tableName, static table => AccessSql.RestorePredicate(typeof(T), table, hasFullAccess: false));

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return null;

        var visibility = Visibility;
        var sql = $"""
                   SELECT * FROM "{tableName}"
                   WHERE "{PrimaryKey}" = @Id AND "Active" = true{visibility}
                   """;

        return await connection.QueryFirstOrDefaultAsync<T>(new CommandDefinition(sql,
            WithAccess(new { Id = id }), transaction(), cancellationToken: cancellationToken));
    }

    public async Task<PaginatedResult<T?>> GetAllAsync(PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        // Both transports reach here; invalid or missing paging, or a filter these rows can't apply,
        // is a domain rule violation (400 / InvalidArgument).
        pagination = PaginationParams.Require(pagination, typeof(T));
        var validSortColumn = ValidateSortColumn(pagination.SortColumn);
        var ids = pagination.GetIds();
        var validSortOrder = pagination.SortOrder == "DESC" ? "DESC" : "ASC";
        var searchPattern = pagination.GetSearchPattern();
        var searchClause = searchPattern is not null ? SearchClause : string.Empty;
        var idsClause = ids.Length > 0 ? """ AND "Id" = ANY(@Ids)""" : string.Empty;
        var (filterClause, filterValues) = FilterClause(pagination);
        var visibility = Visibility;
        var filter = $"""WHERE "Active" = true{searchClause}{idsClause}{filterClause}{visibility}""";
        var useFastCount = string.IsNullOrEmpty(visibility)
            && searchPattern is null
            && ids.Length == 0
            && string.IsNullOrEmpty(filterClause);
        var countSql = useFastCount
            ? """SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = @CountTableName;"""
            : $"""SELECT COUNT(*) FROM "{tableName}" {filter};""";

        var sql = $"""
                   SELECT * FROM "{tableName}"
                   {filter}
                   ORDER BY "{validSortColumn}" {validSortOrder}, "Id" ASC
                   OFFSET @Offset LIMIT @PageSize;

                   {countSql}
                   """;

        var parameters = WithAccess(new
        {
            pagination.Offset,
            pagination.PageSize,
            Search = searchPattern,
            Ids = ids,
            CountTableName = tableName
        });
        parameters.AddDynamicParams(filterValues);
        var command = new CommandDefinition(sql, parameters, transaction(), cancellationToken: cancellationToken);

        await using var multi = await connection.QueryMultipleAsync(command);

        return new PaginatedResult<T?>
        {
            Data = await multi.ReadAsync<T>(),
            TotalCount = await multi.ReadSingleAsync<int>(),
            PageNumber = pagination.PageNumber.GetValueOrDefault(),
            PageSize = pagination.PageSize.GetValueOrDefault()
        };
    }

    public async Task<Guid> AddAsync(T? entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await accessGuard.EnsureCanWriteAsync(ResourceAccess.TargetOf(entity), AccessOperation.Create, Session(), cancellationToken);

        var columns = GetColumns(excludeKey: false);
        var properties = GetPropertyNames(excludeKey: false);

        var sql = $"""
                   INSERT INTO "{tableName}" ({columns})
                   VALUES ({properties}) RETURNING "Id"
                   """;

        return await connection.ExecuteScalarAsync<Guid>(new CommandDefinition(sql, entity, transaction(), cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(T? entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return await UpdateCoreAsync(entity, expectedVersion: null, cancellationToken) == UpdateOutcome.Updated;
    }

    public Task<UpdateOutcome> UpdateIfVersionAsync(T entity, DateTime expectedVersion, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return UpdateCoreAsync(entity, expectedVersion, cancellationToken);
    }

    public async Task<bool> RemoveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var distinctIds = BatchIds.Normalize(ids);

        var ambient = transaction();
        await using var local = ambient is null ? await BeginLocalTransactionAsync(cancellationToken) : null;
        var current = ambient ?? local;

        // Lock the batch in a stable order: concurrent overlapping batches queue instead of
        // deadlocking, and nothing can move or remove these rows between the check and the write.
        var rows = (await connection.QueryAsync<T>(new CommandDefinition($"""
            SELECT * FROM "{tableName}" WHERE "Id" = ANY(@Ids) AND "Active" = true{Visibility}
            ORDER BY "Id" FOR UPDATE
            """, WithAccess(new { Ids = distinctIds }), current, cancellationToken: cancellationToken))).ToArray();
        if (rows.Length != distinctIds.Length)
        {
            if (local is not null) await local.RollbackAsync(CancellationToken.None);
            return false;
        }

        var targets = rows.Select(ResourceAccess.TargetOf).Distinct().ToArray();
        if (accessGuard is AccessGuard concrete)
        {
            concrete.EnsureCanWriteVerifiedVisible(targets, AccessOperation.Modify);
        }
        else
        {
            var session = new DatabaseSession(connection, current);
            await accessGuard.EnsureCanWriteManyAsync(targets, AccessOperation.Modify, session, cancellationToken);
        }

        var affected = await connection.ExecuteAsync(new CommandDefinition($"""
            UPDATE "{tableName}" SET "Active" = false, "DeletedAt" = now()
            WHERE "Id" = ANY(@Ids) AND "Active" = true
            """, new { Ids = distinctIds }, current, cancellationToken: cancellationToken));
        if (affected != distinctIds.Length)
        {
            if (local is not null) await local.RollbackAsync(CancellationToken.None);
            return false;
        }

        if (local is not null) await local.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RestoreManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var distinctIds = BatchIds.Normalize(ids, "restored");

        var ambient = transaction();
        await using var local = ambient is null ? await BeginLocalTransactionAsync(cancellationToken) : null;
        var current = ambient ?? local;

        // Same locking as removal: only removed rows the caller may see, in a stable order.
        var rows = (await connection.QueryAsync<T>(new CommandDefinition($"""
            SELECT * FROM "{tableName}" WHERE "Id" = ANY(@Ids) AND NOT "Active"{RestoreVisibility}
            ORDER BY "Id" FOR UPDATE
            """, WithAccess(new { Ids = distinctIds }), current, cancellationToken: cancellationToken))).ToArray();
        if (rows.Length != distinctIds.Length)
        {
            if (local is not null) await local.RollbackAsync(CancellationToken.None);
            return false;
        }

        var session = new DatabaseSession(connection, current);
        var targets = rows.Select(ResourceAccess.TargetOf).Distinct().ToArray();
        // Only Project restores defer authorization past UPDATE because the Project_RestoreLinks trigger
        // reactivates the caller's UserProjects rows during the UPDATE. All other resources must
        // authorize before mutating or firing child parent-integrity triggers.
        var deferAuth = ResourceAccess.KindOf(typeof(T)) == ResourceAccessKind.Project;
        if (!deferAuth)
        {
            if (accessGuard is AccessGuard concrete)
                concrete.EnsureCanWriteVerifiedVisible(targets, AccessOperation.Modify);
            else
                await accessGuard.EnsureCanWriteManyAsync(targets, AccessOperation.Modify, session, cancellationToken);
        }

        // The relationship triggers still apply: a row whose parent is removed can't come back (23503),
        // and rows removed together with this one (membership links) come back with it.
        var affected = await connection.ExecuteAsync(new CommandDefinition($"""
            UPDATE "{tableName}" SET "Active" = true, "DeletedAt" = NULL
            WHERE "Id" = ANY(@Ids) AND NOT "Active"
            """, new { Ids = distinctIds }, current, cancellationToken: cancellationToken));
        if (affected != distinctIds.Length)
        {
            if (local is not null) await local.RollbackAsync(CancellationToken.None);
            return false;
        }

        if (deferAuth)
        {
            await accessGuard.EnsureCanWriteManyAsync(targets, AccessOperation.Modify, session, cancellationToken);
        }

        if (local is not null) await local.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return false;

        // Identity checks deliberately ignore visibility and soft-delete status: an id is taken
        // across active and removed rows alike.
        var sql = $"""
                   SELECT EXISTS(SELECT 1 FROM "{tableName}"
                   WHERE "{PrimaryKey}" = @Id)
                   """;

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new { Id = id }, transaction(), cancellationToken: cancellationToken));
    }

    private async Task<UpdateOutcome> UpdateCoreAsync(T entity, DateTime? expectedVersion, CancellationToken cancellationToken)
    {
        var ambient = transaction();
        await using var local = ambient is null ? await BeginLocalTransactionAsync(cancellationToken) : null;
        var current = ambient ?? local;

        // Lock the active visible row inside the transaction so authorization, version checks and
        // the update observe the same row state and cannot race a concurrent removal or membership change.
        var original = await connection.QueryFirstOrDefaultAsync<T>(new CommandDefinition($"""
            SELECT * FROM "{tableName}"
            WHERE "{PrimaryKey}" = @Id AND "Active" = true{Visibility}
            FOR UPDATE
            """, WithAccess(new { entity.Id }), current, cancellationToken: cancellationToken));
        if (original is null)
        {
            if (local is not null) await local.RollbackAsync(CancellationToken.None);
            return UpdateOutcome.NotFound;
        }

        var session = new DatabaseSession(connection, current);
        var originalTarget = ResourceAccess.TargetOf(original);
        var newTarget = ResourceAccess.TargetOf(entity);
        if (accessGuard is AccessGuard concrete)
            concrete.EnsureCanWriteVerifiedVisible([originalTarget], AccessOperation.Modify);
        else
            await accessGuard.EnsureCanWriteAsync(originalTarget, AccessOperation.Modify, session, cancellationToken);
        if (newTarget != originalTarget)
            await accessGuard.EnsureCanWriteAsync(newTarget, AccessOperation.Reassign, session, cancellationToken);

        int affected;
        if (expectedVersion is { } version)
        {
            var values = new DynamicParameters(entity);
            values.Add("ExpectedVersion", Guard.Utc(version));
            affected = await connection.ExecuteAsync(new CommandDefinition($"""
                UPDATE "{tableName}" SET {GetUpdateAssignments()}
                WHERE "{PrimaryKey}" = @Id AND "Active" = true AND COALESCE("UpdatedAt", "CreatedAt") = @ExpectedVersion
                """, values, current, cancellationToken: cancellationToken));
            if (affected == 0)
            {
                if (local is not null) await local.RollbackAsync(CancellationToken.None);
                return UpdateOutcome.VersionConflict;
            }
        }
        else
        {
            affected = await connection.ExecuteAsync(new CommandDefinition($"""
                UPDATE "{tableName}"
                SET {GetUpdateAssignments()}
                WHERE "{PrimaryKey}" = @Id AND "Active" = true
                """, entity, current, cancellationToken: cancellationToken));
            if (affected == 0)
            {
                if (local is not null) await local.RollbackAsync(CancellationToken.None);
                return UpdateOutcome.NotFound;
            }
        }

        if (local is not null) await local.CommitAsync(cancellationToken);
        return UpdateOutcome.Updated;
    }

    /// <summary>
    /// The relation and date filters as extra <c>AND</c> predicates. They only narrow the visible rows;
    /// column names come from the entity's own properties and values are always parameters.
    /// </summary>
    private static (string Clause, DynamicParameters Values) FilterClause(PaginationParams pagination)
    {
        var clause = new StringBuilder();
        var values = new DynamicParameters();
        foreach (var (column, value) in pagination.GetRelationFilters())
        {
            var canonical = CachedPropertyNames.Value[column];
            clause.Append($" AND \"{canonical}\" = @Filter{canonical}");
            values.Add("Filter" + canonical, value);
        }

        // A single date (KeepDate) falls inside [from, to); a period (StartDate..EndDate) overlaps it.
        var (from, to) = pagination.GetDateRange();
        if (PaginationParams.DateColumnsOf(typeof(T)) is var (start, end))
        {
            if (from is not null)
            {
                clause.Append($" AND \"{end}\" >= @DateFrom");
                values.Add("DateFrom", from);
            }

            if (to is not null)
            {
                clause.Append($" AND \"{start}\" < @DateTo");
                values.Add("DateTo", to);
            }
        }

        return (clause.ToString(), values);
    }

    private DatabaseSession Session() => new(connection, transaction());

    private async Task<NpgsqlTransaction> BeginLocalTransactionAsync(CancellationToken cancellationToken)
    {
        if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync(cancellationToken);
        return await connection.BeginTransactionAsync(cancellationToken);
    }

    private DynamicParameters WithAccess(object values)
    {
        var parameters = new DynamicParameters(values);
        parameters.AddDynamicParams(AccessSql.Parameters(currentUser));
        return parameters;
    }

    private static string BuildSearchClause()
    {
        var searchColumns = new[] { "Name", "Description", "Login" }.Where(CachedPropertyNames.Value.ContainsKey).ToArray();
        return searchColumns.Length > 0
            ? " AND (" + string.Join(" OR ", searchColumns.Select(column => $"\"{column}\" ILIKE @Search ESCAPE '\\'")) + ")"
            : string.Empty;
    }

    private static string ValidateSortColumn(string? column)
    {
        return !string.IsNullOrWhiteSpace(column)
            && !UnsortableColumns.Contains(column)
            && CachedPropertyNames.Value.TryGetValue(column, out var canonicalName)
            ? canonicalName
            : PrimaryKey;
    }

    private static IEnumerable<PropertyInfo> GetProperties(bool excludeKey = false)
    {
        var properties = CachedProperties.Value.Where(IsColumnProperty);

        return excludeKey
            ? properties.Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            : properties;
    }

    private static bool IsColumnProperty(PropertyInfo property)
    {
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        return type.IsPrimitive
            || type.IsEnum
            || type == typeof(string)
            || type == typeof(Guid)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(decimal);
    }

    private static string GetColumns(bool excludeKey = false)
    {
        return string.Join(", ", GetProperties(excludeKey)
            .Select(p => $"\"{p.Name}\""));
    }

    /// <summary>
    /// SET list for updates: mutable columns only. <c>UpdatedAt</c> always moves forward from the
    /// stored version, so versions stay monotonic even if application clocks disagree.
    /// </summary>
    internal static string GetUpdateAssignments()
    {
        return string.Join(", ", GetProperties(excludeKey: true)
            .Where(p => !ImmutableColumns.Contains(p.Name))
            .Select(p => p.Name == "UpdatedAt"
                ? "\"UpdatedAt\" = GREATEST(@UpdatedAt, COALESCE(\"UpdatedAt\", \"CreatedAt\") + interval '1 microsecond')"
                : $"\"{p.Name}\" = @{p.Name}"));
    }

    private static string GetPropertyNames(bool excludeKey = false)
    {
        return string.Join(", ", GetProperties(excludeKey)
            .Select(p => $"@{p.Name}"));
    }
}
