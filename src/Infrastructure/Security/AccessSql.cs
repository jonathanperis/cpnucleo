namespace Infrastructure.Security;

/// <summary>
/// SQL visibility predicates derived from <see cref="ResourceAccess"/>. They expect the
/// <c>@AccessAll</c> and <c>@AccessUserId</c> parameters produced by <see cref="Parameters"/>.
/// </summary>
public static class AccessSql
{
    private const string MemberProjects =
        """SELECT up."ProjectId" FROM "UserProjects" up WHERE up."UserId" = @AccessUserId AND up."Active" """;

    private const string MemberAssignments =
        """SELECT a."Id" FROM "Assignments" a JOIN "UserProjects" up ON up."ProjectId" = a."ProjectId" AND up."Active" WHERE a."Active" AND up."UserId" = @AccessUserId""";

    /// <summary>An <c>AND (...)</c> clause restricting rows of <paramref name="entityType"/> to what the caller may read.</summary>
    public static string ReadPredicate(Type entityType) => ResourceAccess.KindOf(entityType) switch
    {
        ResourceAccessKind.Reference => string.Empty,
        ResourceAccessKind.UserAdministration => """ AND (@AccessAll OR "Id" = @AccessUserId)""",
        ResourceAccessKind.Project => $""" AND (@AccessAll OR "Id" IN ({MemberProjects}))""",
        ResourceAccessKind.ProjectScoped => $""" AND (@AccessAll OR "ProjectId" IN ({MemberProjects}))""",
        ResourceAccessKind.AssignmentScoped => $""" AND (@AccessAll OR "AssignmentId" IN ({MemberAssignments}))""",
        var kind => throw new InvalidOperationException($"Unsupported access kind {kind}.")
    };

    /// <summary>
    /// An <c>AND (...)</c> clause restricting rows of <paramref name="entityType"/> to what the caller may read,
    /// branched on <paramref name="hasFullAccess"/> in C#. Omitting <c>@AccessAll OR</c> around <c>IN (SELECT ...)</c>
    /// allows PostgreSQL's <c>pull_up_sublinks</c> to rewrite the filter into an index-driven semi-join instead of a
    /// non-indexable hashed SubPlan scanning the full table.
    /// </summary>
    public static string ReadPredicate(Type entityType, bool hasFullAccess)
    {
        if (hasFullAccess) return string.Empty;

        return ResourceAccess.KindOf(entityType) switch
        {
            ResourceAccessKind.Reference => string.Empty,
            ResourceAccessKind.UserAdministration => """ AND "Id" = @AccessUserId""",
            ResourceAccessKind.Project => $""" AND "Id" IN ({MemberProjects})""",
            ResourceAccessKind.ProjectScoped => $""" AND "ProjectId" IN ({MemberProjects})""",
            ResourceAccessKind.AssignmentScoped => $""" AND "AssignmentId" IN ({MemberAssignments})""",
            var kind => throw new InvalidOperationException($"Unsupported access kind {kind}.")
        };
    }

    /// <summary>
    /// Like <see cref="ReadPredicate(Type)"/>, for soft-deleted rows of <paramref name="table"/> about to be
    /// restored. Removing a project also removes its memberships, so a member still sees a project
    /// whose membership was removed together with it (same <c>DeletedAt</c>); restoring the project
    /// brings that membership back.
    /// </summary>
    public static string RestorePredicate(Type entityType, string table) => ResourceAccess.KindOf(entityType) switch
    {
        ResourceAccessKind.Project => $"""
             AND (@AccessAll OR "Id" IN (SELECT up."ProjectId" FROM "UserProjects" up
                                         WHERE up."UserId" = @AccessUserId
                                           AND (up."Active" OR up."DeletedAt" = "{table}"."DeletedAt")))
            """,
        _ => ReadPredicate(entityType)
    };

    /// <summary>
    /// Like <see cref="ReadPredicate(Type, bool)"/>, for soft-deleted rows of <paramref name="table"/> about to be
    /// restored, omitting the <c>@AccessAll OR</c> wrapper so PostgreSQL can pull up the subquery into a semi-join.
    /// </summary>
    public static string RestorePredicate(Type entityType, string table, bool hasFullAccess)
    {
        if (hasFullAccess) return string.Empty;

        return ResourceAccess.KindOf(entityType) switch
        {
            ResourceAccessKind.Project => $"""
                 AND "Id" IN (SELECT up."ProjectId" FROM "UserProjects" up
                              WHERE up."UserId" = @AccessUserId
                                AND (up."Active" OR up."DeletedAt" = "{table}"."DeletedAt"))
                """,
            _ => ReadPredicate(entityType, hasFullAccess: false)
        };
    }

    public static object Parameters(ICurrentUser currentUser) => new
    {
        AccessAll = currentUser.HasFullAccess,
        AccessUserId = currentUser.UserId ?? Guid.Empty
    };
}
