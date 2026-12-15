namespace Infrastructure.Security;

/// <summary>
/// Write-side enforcement of <see cref="ResourceAccess"/>, shared by EF Core (through
/// <see cref="AccessGuardInterceptor"/>) and the Dapper repositories, and therefore by REST and gRPC.
/// </summary>
public sealed class AccessGuard(ICurrentUser currentUser, NpgsqlDataSource dataSource) : IAccessGuard
{
    public async Task EnsureCanWriteAsync(AccessTarget target, AccessOperation operation, DatabaseSession? session = null, CancellationToken cancellationToken = default)
    {
        if (currentUser.HasFullAccess) return;
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Authentication is required.");

        switch (ResourceAccess.KindOf(target.EntityType))
        {
            case ResourceAccessKind.Reference:
                throw new AccessDeniedException("Only administrators can change shared catalog data.");
            case ResourceAccessKind.UserAdministration:
                throw new AccessDeniedException("User administration requires an administrator.");
            case ResourceAccessKind.Project when operation == AccessOperation.Create:
                break;
            case ResourceAccessKind.Project:
            case ResourceAccessKind.ProjectScoped:
                await RequireAsync(IsProjectMemberSql, userId, target.ProjectId, operation, session, cancellationToken).ConfigureAwait(false);
                break;
            case ResourceAccessKind.AssignmentScoped:
                await RequireAsync(IsAssignmentMemberSql, userId, target.AssignmentId, operation, session, cancellationToken).ConfigureAwait(false);
                break;
        }

        if (ResourceAccess.IsOwnedByUser(target.EntityType) && target.OwnerUserId != userId)
            throw new AccessDeniedException("You can only record and change your own appointments.");
    }

    public async Task EnsureCanWriteManyAsync(
        IReadOnlyCollection<AccessTarget> targets,
        AccessOperation operation,
        DatabaseSession? session = null,
        CancellationToken cancellationToken = default)
    {
        if (targets.Count == 0 || currentUser.HasFullAccess) return;
        if (targets.Count == 1)
        {
            await EnsureCanWriteAsync(targets.First(), operation, session, cancellationToken).ConfigureAwait(false);
            return;
        }

        var userId = currentUser.UserId ?? throw new AccessDeniedException("Authentication is required.");
        HashSet<Guid>? projectIds = null;
        HashSet<Guid>? assignmentIds = null;

        foreach (var target in targets)
        {
            switch (ResourceAccess.KindOf(target.EntityType))
            {
                case ResourceAccessKind.Reference:
                    throw new AccessDeniedException("Only administrators can change shared catalog data.");
                case ResourceAccessKind.UserAdministration:
                    throw new AccessDeniedException("User administration requires an administrator.");
                case ResourceAccessKind.Project when operation == AccessOperation.Create:
                    break;
                case ResourceAccessKind.Project:
                case ResourceAccessKind.ProjectScoped:
                    if (target.ProjectId is { } projectId && projectId != Guid.Empty)
                        (projectIds ??= []).Add(projectId);
                    else
                        ThrowMembershipFailure(operation);
                    break;
                case ResourceAccessKind.AssignmentScoped:
                    if (target.AssignmentId is { } assignmentId && assignmentId != Guid.Empty)
                        (assignmentIds ??= []).Add(assignmentId);
                    else
                        ThrowMembershipFailure(operation);
                    break;
            }
        }

        if (projectIds is { Count: > 0 })
            await RequireManyAsync(CountMemberProjectsSql, userId, projectIds, operation, session, cancellationToken).ConfigureAwait(false);

        if (assignmentIds is { Count: > 0 })
            await RequireManyAsync(CountMemberAssignmentsSql, userId, assignmentIds, operation, session, cancellationToken).ConfigureAwait(false);

        // Run owner checks after membership checks so invisible foreign rows still report 404 before 403.
        foreach (var target in targets)
        {
            if (ResourceAccess.IsOwnedByUser(target.EntityType) && target.OwnerUserId != userId)
                throw new AccessDeniedException("You can only record and change your own appointments.");
        }
    }

    /// <summary>
    /// Enforces write-only rules (admin-only resources and row ownership) for rows whose project/assignment
    /// membership was already verified in the same transaction by <c>SELECT ... FOR UPDATE</c> with
    /// <see cref="AccessSql.ReadPredicate(Type, bool)"/>.
    /// </summary>
    internal void EnsureCanWriteVerifiedVisible(IReadOnlyCollection<AccessTarget> targets, AccessOperation operation)
    {
        if (targets.Count == 0 || currentUser.HasFullAccess) return;
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Authentication is required.");

        foreach (var target in targets)
        {
            switch (ResourceAccess.KindOf(target.EntityType))
            {
                case ResourceAccessKind.Reference:
                    throw new AccessDeniedException("Only administrators can change shared catalog data.");
                case ResourceAccessKind.UserAdministration:
                    throw new AccessDeniedException("User administration requires an administrator.");
                case ResourceAccessKind.Project when operation == AccessOperation.Create:
                    break;
            }

            if (ResourceAccess.IsOwnedByUser(target.EntityType) && target.OwnerUserId != userId)
                throw new AccessDeniedException("You can only record and change your own appointments.");
        }
    }

    private const string IsProjectMemberSql = """
        SELECT EXISTS (SELECT 1 FROM "UserProjects"
                       WHERE "UserId" = @UserId AND "ProjectId" = @Id AND "Active")
        """;

    private const string IsAssignmentMemberSql = """
        SELECT EXISTS (SELECT 1 FROM "Assignments" a
                       JOIN "UserProjects" up ON up."ProjectId" = a."ProjectId" AND up."Active"
                       WHERE a."Id" = @Id AND up."UserId" = @UserId)
        """;

    private const string CountMemberProjectsSql = """
        SELECT COUNT(DISTINCT "ProjectId") FROM "UserProjects"
        WHERE "UserId" = @UserId AND "ProjectId" = ANY(@Ids) AND "Active"
        """;

    private const string CountMemberAssignmentsSql = """
        SELECT COUNT(DISTINCT a."Id") FROM "Assignments" a
        JOIN "UserProjects" up ON up."ProjectId" = a."ProjectId" AND up."Active"
        WHERE a."Id" = ANY(@Ids) AND up."UserId" = @UserId
        """;

    private async Task RequireAsync(string sql, Guid userId, Guid? id, AccessOperation operation, DatabaseSession? session, CancellationToken cancellationToken)
    {
        if (id is { } value && value != Guid.Empty && await IsMemberAsync(sql, userId, value, session, cancellationToken).ConfigureAwait(false))
            return;

        ThrowMembershipFailure(operation);
    }

    private async Task RequireManyAsync(string sql, Guid userId, HashSet<Guid> ids, AccessOperation operation, DatabaseSession? session, CancellationToken cancellationToken)
    {
        var distinctIds = ids.ToArray();
        var count = await CountMembersAsync(sql, userId, distinctIds, session, cancellationToken).ConfigureAwait(false);
        if (count == distinctIds.Length) return;

        ThrowMembershipFailure(operation);
    }

    // An existing row of a project the caller doesn't belong to is invisible to them: report it
    // as missing, exactly like the read paths do. Targeting a foreign project is a denial.
    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private static void ThrowMembershipFailure(AccessOperation operation)
    {
        if (operation == AccessOperation.Modify) throw new RecordNotFoundException();
        throw new AccessDeniedException("You are not a member of the project.");
    }

    private async Task<bool> IsMemberAsync(string sql, Guid userId, Guid id, DatabaseSession? session, CancellationToken cancellationToken)
    {
        var parameters = new { UserId = userId, Id = id };
        if (session is not null)
        {
            // Same connection and transaction as the write: no second pooled connection, and rows the
            // caller's transaction already wrote are visible.
            return await session.Connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                sql, parameters, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            sql, parameters, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private async Task<int> CountMembersAsync(string sql, Guid userId, Guid[] ids, DatabaseSession? session, CancellationToken cancellationToken)
    {
        var parameters = new { UserId = userId, Ids = ids };
        if (session is not null)
        {
            return await session.Connection.ExecuteScalarAsync<int>(new CommandDefinition(
                sql, parameters, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            sql, parameters, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }
}
