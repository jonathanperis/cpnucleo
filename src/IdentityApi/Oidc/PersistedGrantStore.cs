using Dapper;
using Open.IdentityServer.Models;
using Open.IdentityServer.Stores;

namespace IdentityApi.Oidc;

/// <summary>
/// PostgreSQL store for authorization codes and refresh tokens (<c>IdentityPersistedGrants</c>).
/// Keys arrive already hashed by the server, so raw token handles never reach the database.
/// </summary>
public sealed class PersistedGrantStore(NpgsqlDataSource dataSource) : IPersistedGrantStore
{
    public readonly record struct ConsumeGrantResult(PersistedGrant? Grant, bool AlreadyConsumed);

    private const string Columns = """
        "Key", "Type", "SubjectId", "SessionId", "ClientId", "Description", "CreationTime", "Expiration", "ConsumedTime", "Data"
        """;

    public async Task StoreAsync(PersistedGrant grant)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        if (!string.IsNullOrWhiteSpace(grant.SessionId))
        {
            await using var transaction = await connection.BeginTransactionAsync();
            var sessionEnded = await connection.QuerySingleOrDefaultAsync<DateTime?>(new CommandDefinition("""
                SELECT "EndedAt" FROM "IdentitySessions" WHERE "Id" = @SessionId FOR SHARE
                """, new { grant.SessionId }, transaction));
            if (sessionEnded is not null)
            {
                await transaction.RollbackAsync();
                return;
            }

            await UpsertAsync(connection, transaction, grant);
            await transaction.CommitAsync();
            return;
        }

        await UpsertAsync(connection, transaction: null, grant);
    }

    public async Task<PersistedGrant?> GetAsync(string key)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<PersistedGrant>(
            $"""SELECT {Columns} FROM "IdentityPersistedGrants" WHERE "Key" = @key""", new { key });
    }

    /// <summary>
    /// Atomically marks a grant as consumed when it has not yet been consumed.
    /// Returns <see langword="true"/> only for the single winning caller.
    /// </summary>
    public async Task<bool> TryConsumeAsync(string key, DateTime consumedAt, CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE "IdentityPersistedGrants"
            SET "ConsumedTime" = @consumedAt
            WHERE "Key" = @key AND "ConsumedTime" IS NULL
            """, new { key, consumedAt = Utc(consumedAt) }, cancellationToken: cancellationToken));
        return affected == 1;
    }

    /// <summary>
    /// Atomically consumes and returns an unconsumed grant of <paramref name="grantType"/>,
    /// or reports whether a matching row was already consumed.
    /// </summary>
    public async Task<ConsumeGrantResult> TryConsumeGrantAsync(
        string key,
        string grantType,
        DateTime consumedAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var consumed = await connection.QuerySingleOrDefaultAsync<PersistedGrant>(new CommandDefinition($"""
            UPDATE "IdentityPersistedGrants"
            SET "ConsumedTime" = @consumedAt
            WHERE "Key" = @key AND "Type" = @grantType AND "ConsumedTime" IS NULL
            RETURNING {Columns}
            """, new { key, grantType, consumedAt = Utc(consumedAt) }, cancellationToken: cancellationToken));

        if (consumed is not null)
        {
            return new ConsumeGrantResult(consumed, AlreadyConsumed: false);
        }

        var existing = await connection.QuerySingleOrDefaultAsync<PersistedGrant>(new CommandDefinition(
            $"""SELECT {Columns} FROM "IdentityPersistedGrants" WHERE "Key" = @key AND "Type" = @grantType""",
            new { key, grantType }, cancellationToken: cancellationToken));

        return new ConsumeGrantResult(existing, AlreadyConsumed: existing is not null);
    }

    public async Task<IEnumerable<PersistedGrant>> GetAllAsync(PersistedGrantFilter filter)
    {
        Open.IdentityServer.Extensions.PersistedGrantFilterExtensions.Validate(filter);
        var (where, parameters) = Where(filter);
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<PersistedGrant>($"""SELECT {Columns} FROM "IdentityPersistedGrants" WHERE {where}""", parameters)).ToList();
    }

    public async Task RemoveAsync(string key)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await connection.ExecuteAsync("""DELETE FROM "IdentityPersistedGrants" WHERE "Key" = @key""", new { key });
    }

    public async Task RemoveAllAsync(PersistedGrantFilter filter)
    {
        Open.IdentityServer.Extensions.PersistedGrantFilterExtensions.Validate(filter);
        var (where, parameters) = Where(filter);
        await using var connection = await dataSource.OpenConnectionAsync();
        await connection.ExecuteAsync($"""DELETE FROM "IdentityPersistedGrants" WHERE {where}""", parameters);
    }

    private static Task UpsertAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, PersistedGrant grant) =>
        connection.ExecuteAsync($"""
            INSERT INTO "IdentityPersistedGrants" ({Columns})
            VALUES (@Key, @Type, @SubjectId, @SessionId, @ClientId, @Description, @CreationTime, @Expiration, @ConsumedTime, @Data)
            ON CONFLICT ("Key") DO UPDATE SET
                "Type" = excluded."Type", "SubjectId" = excluded."SubjectId", "SessionId" = excluded."SessionId",
                "ClientId" = excluded."ClientId", "Description" = excluded."Description", "CreationTime" = excluded."CreationTime",
                "Expiration" = excluded."Expiration",
                "ConsumedTime" = COALESCE("IdentityPersistedGrants"."ConsumedTime", excluded."ConsumedTime"),
                "Data" = excluded."Data"
            """, new
        {
            grant.Key,
            grant.Type,
            grant.SubjectId,
            grant.SessionId,
            grant.ClientId,
            grant.Description,
            CreationTime = Utc(grant.CreationTime),
            Expiration = Utc(grant.Expiration),
            ConsumedTime = Utc(grant.ConsumedTime),
            grant.Data
        }, transaction);

    /// <summary>Only the filter's own columns, always parameterized.</summary>
    private static (string Where, DynamicParameters Parameters) Where(PersistedGrantFilter filter)
    {
        var clauses = new List<string>();
        var parameters = new DynamicParameters();
        void Add(string column, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            clauses.Add($"\"{column}\" = @{column}");
            parameters.Add(column, value);
        }

        Add("SubjectId", filter.SubjectId);
        Add("SessionId", filter.SessionId);
        Add("ClientId", filter.ClientId);
        Add("Type", filter.Type);
        return (string.Join(" AND ", clauses), parameters);
    }

    internal static string HashGrantKey(string handle, string grantType) =>
        $"{handle}:{grantType}".Sha256(handle.EndsWith("-1", StringComparison.Ordinal));

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? Utc(DateTime? value) => value is { } date ? Utc(date) : null;
}
