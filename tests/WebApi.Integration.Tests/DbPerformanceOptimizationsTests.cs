using System.Security.Claims;
using Application.Common.Security;
using Dapper;
using Domain.Common;
using Domain.Common.Security;
using Domain.Entities;
using Domain.Models;
using Domain.Repositories;
using Infrastructure.Common.Context;
using Infrastructure.Migrations;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace WebApi.Integration.Tests;

[Collection("IsolatedDatabase")]
public class DbPerformanceOptimizationsTests(IsolatedDatabase database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static readonly string[] ExpectedPerformanceIndexes =
    [
        "IX_Assignments_Name_Id_Active",
        "IX_Projects_Name_Id_Active",
        "IX_Users_Name_Id_Active",
        "IX_Organizations_Name_Id_Active",
        "IX_Workflows_Name_Id_Active",
        "IX_Impediments_Name_Id_Active",
        "IX_AssignmentTypes_Name_Id_Active",
        "IX_Appointments_Description_Id_Active",
        "IX_AssignmentImpediments_Description_Id_Active",
        "IX_Workflows_Order_Id_Active",
        "IX_Appointments_UserId_KeepDate_Id_Active",
        "IX_Assignments_ProjectId_EndDate_Id_Active",
        "IX_IdentityPersistedGrants_SessionId"
    ];

    [Fact]
    public async Task Migration_UpAndDown_RoundTripsCleanlyWithIndexesAndActiveRowCounts()
    {
        var connectionString = await database.CreateDatabaseAsync();

        // Start at the previous migration and seed an organization before upgrading.
        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            await db.GetService<IMigrator>().MigrateAsync("20261213171300_HardenConstraintsAndIndexes", Cancellation);
            db.Organizations.Add(Organization.Create("Pre-migration Org", "Seeded before upgrade"));
            await db.SaveChangesAsync(Cancellation);
        }

        // Upgrade to latest.
        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.Database.HasPendingModelChanges().ShouldBeFalse();
            await db.Database.MigrateAsync(Cancellation);
        }

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(Cancellation);

        var presentIndexes = (await conn.QueryAsync<string>(
            """SELECT indexname FROM pg_indexes WHERE schemaname = 'public' AND indexname = ANY(@Names)""",
            new { Names = ExpectedPerformanceIndexes })).ToHashSet(StringComparer.Ordinal);
        foreach (var indexName in ExpectedPerformanceIndexes)
            presentIndexes.ShouldContain(indexName);

        var shardRowCount = await conn.ExecuteScalarAsync<int>("""SELECT count(*) FROM "ActiveRowCounts" """);
        shardRowCount.ShouldBe(PerformanceIndexesAndRowCounts.EntityTables.Length * PerformanceIndexesAndRowCounts.ShardCount);

        var seededOrgCount = await conn.ExecuteScalarAsync<int>(
            """SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = 'Organizations'""");
        seededOrgCount.ShouldBe(1);

        // Roll back cleanly to the previous migration.
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.GetService<IMigrator>().MigrateAsync("20261213171300_HardenConstraintsAndIndexes", Cancellation);

        var remainingIndexes = await conn.ExecuteScalarAsync<int>(
            """SELECT count(*) FROM pg_indexes WHERE schemaname = 'public' AND indexname = ANY(@Names)""",
            new { Names = ExpectedPerformanceIndexes });
        remainingIndexes.ShouldBe(0);

        var counterTableExists = await conn.ExecuteScalarAsync<bool>(
            """SELECT to_regclass('public."ActiveRowCounts"') IS NOT NULL""");
        counterTableExists.ShouldBeFalse();

        // Re-apply latest migration cleanly and confirm pre-existing rows are recounted.
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.Database.MigrateAsync(Cancellation);

        var reappliedOrgCount = await conn.ExecuteScalarAsync<int>(
            """SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = 'Organizations'""");
        reappliedOrgCount.ShouldBe(1);
    }

    [Fact]
    public async Task ActiveRowCounts_StayExactAcrossInsertsUpdatesCascadesRestoresRollbacksAndTruncates()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.Database.MigrateAsync(Cancellation);

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        var admin = StaticCurrentUser.System;
        var guard = new AccessGuard(admin, dataSource);

        var org = Organization.Create("Acme Org", "Desc");
        var projectA = Project.Create("Project A", org.Id);
        var projectB = Project.Create("Project B", org.Id);
        var workflow = Workflow.Create("In Progress", 1);
        var type = AssignmentType.Create("Feature");
        var impediment = Impediment.Create("Blocked");
        var user = User.Create("Alice", "alice@cpnucleo.test", new PasswordHash("hash", "salt"));
        var userProjectA = UserProject.Create(user.Id, projectA.Id);
        var userProjectB = UserProject.Create(user.Id, projectB.Id);
        var now = DateTime.UtcNow;
        var assignment1 = Assignment.Create("Task 1", "Desc 1", now, now.AddHours(4), 4, projectA.Id, workflow.Id, user.Id, type.Id);
        var assignment2 = Assignment.Create("Task 2", "Desc 2", now, now.AddHours(4), 4, projectA.Id, workflow.Id, user.Id, type.Id);
        var assignment3 = Assignment.Create("Task 3", "Desc 3", now, now.AddHours(4), 4, projectA.Id, workflow.Id, user.Id, type.Id);
        var appointment = Appointment.Create("Work log", now, 2, assignment1.Id, user.Id);
        var assignmentImpediment = AssignmentImpediment.Create("Blocker", assignment1.Id, impediment.Id);
        var userAssignment = UserAssignment.Create(user.Id, assignment1.Id);

        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.AddRange(org, projectA, projectB, workflow, type, impediment, user);
            await db.SaveChangesAsync(Cancellation);
            db.AddRange(userProjectA, userProjectB, assignment1, assignment2, assignment3);
            await db.SaveChangesAsync(Cancellation);
            db.AddRange(appointment, assignmentImpediment, userAssignment);
            await db.SaveChangesAsync(Cancellation);
        }

        await using var conn = await dataSource.OpenConnectionAsync(Cancellation);
        await AssertAllActiveRowCountsExactAsync(conn);

        // Non-lifecycle update must leave ActiveRowCounts unchanged.
        var projectRepo = new ProjectRepository(conn, admin, guard);
        Project.Update(projectA, "Project A Renamed", org.Id);
        (await projectRepo.UpdateAsync(projectA, Cancellation)).ShouldBeTrue();
        await AssertAllActiveRowCountsExactAsync(conn);

        // Batch soft-delete of 2 assignments decrements count exactly.
        var assignmentRepo = new DapperRepository<Assignment>(conn, () => null, "Assignments", admin, guard);
        (await assignmentRepo.RemoveManyAsync([assignment2.Id, assignment3.Id], Cancellation)).ShouldBeTrue();
        await AssertAllActiveRowCountsExactAsync(conn);
        var listAfterRemove = await assignmentRepo.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 }, Cancellation);
        listAfterRemove.TotalCount.ShouldBe(1);

        // Batch restore of 2 assignments increments count back exactly.
        (await assignmentRepo.RestoreManyAsync([assignment2.Id, assignment3.Id], Cancellation)).ShouldBeTrue();
        await AssertAllActiveRowCountsExactAsync(conn);
        var listAfterRestore = await assignmentRepo.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 }, Cancellation);
        listAfterRestore.TotalCount.ShouldBe(3);

        // Cascading soft-delete of projectB must also decrement UserProjects count via nested trigger!
        (await projectRepo.RemoveManyAsync([projectB.Id], Cancellation)).ShouldBeTrue();
        await AssertAllActiveRowCountsExactAsync(conn);
        var projectsAfterRemove = await projectRepo.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 }, Cancellation);
        projectsAfterRemove.TotalCount.ShouldBe(1);

        // Restoring projectB restores its cascaded UserProjects link and increments both counts!
        (await projectRepo.RestoreManyAsync([projectB.Id], Cancellation)).ShouldBeTrue();
        await AssertAllActiveRowCountsExactAsync(conn);
        var projectsAfterRestore = await projectRepo.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 }, Cancellation);
        projectsAfterRestore.TotalCount.ShouldBe(2);

        // Rolled-back transaction must revert both DML and counter delta.
        await using (var tx = await conn.BeginTransactionAsync(Cancellation))
        {
            await conn.ExecuteAsync(
                """UPDATE "Assignments" SET "Active" = false, "DeletedAt" = now() WHERE "Id" = @Id""",
                new { Id = assignment3.Id }, tx);
            await tx.RollbackAsync(Cancellation);
        }
        await AssertAllActiveRowCountsExactAsync(conn);

        // Physical DELETE on inactive vs active rows: only active deletion decrements.
        (await assignmentRepo.RemoveManyAsync([assignment3.Id], Cancellation)).ShouldBeTrue();
        await conn.ExecuteAsync("""DELETE FROM "Assignments" WHERE "Id" = @Id""", new { Id = assignment3.Id });
        await AssertAllActiveRowCountsExactAsync(conn);
        await conn.ExecuteAsync("""DELETE FROM "Assignments" WHERE "Id" = @Id""", new { Id = assignment2.Id });
        await AssertAllActiveRowCountsExactAsync(conn);

        // TRUNCATE resets the counter to zero.
        await conn.ExecuteAsync("""TRUNCATE TABLE "Appointments" CASCADE""");
        await AssertAllActiveRowCountsExactAsync(conn);
        var appointmentCount = await conn.ExecuteScalarAsync<int>(
            """SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = 'Appointments'""");
        appointmentCount.ShouldBe(0);
    }

    [Fact]
    public async Task AccessGuard_BatchedChecksAndRepositories_Preserve404Before403AndMinimizeRoundTrips()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.Database.MigrateAsync(Cancellation);

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        var org = Organization.Create("Org", "Desc");
        var projectAllowed = Project.Create("Allowed Project", org.Id);
        var projectForeign = Project.Create("Foreign Project", org.Id);
        var workflow = Workflow.Create("Backlog", 1);
        var type = AssignmentType.Create("Feature");
        var member = User.Create("Member", "member@cpnucleo.test", new PasswordHash("h1", "s1"));
        var other = User.Create("Other", "other@cpnucleo.test", new PasswordHash("h2", "s2"));
        var now = DateTime.UtcNow;

        var taskAllowed = Assignment.Create("Allowed Task", "Desc", now, now.AddHours(2), 2, projectAllowed.Id, workflow.Id, member.Id, type.Id);
        var taskForeign = Assignment.Create("Foreign Task", "Desc", now, now.AddHours(2), 2, projectForeign.Id, workflow.Id, other.Id, type.Id);
        var ownAppt = Appointment.Create("Own appt", now, 1, taskAllowed.Id, member.Id);
        var otherApptAllowedProject = Appointment.Create("Other appt in allowed project", now, 1, taskAllowed.Id, other.Id);
        var otherApptForeignProject = Appointment.Create("Other appt in foreign project", now, 1, taskForeign.Id, other.Id);

        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.AddRange(org, projectAllowed, projectForeign, workflow, type, member, other);
            await db.SaveChangesAsync(Cancellation);
            db.AddRange(
                UserProject.Create(member.Id, projectAllowed.Id),
                UserProject.Create(other.Id, projectAllowed.Id),
                UserProject.Create(other.Id, projectForeign.Id),
                taskAllowed, taskForeign);
            await db.SaveChangesAsync(Cancellation);
            db.AddRange(ownAppt, otherApptAllowedProject, otherApptForeignProject);
            await db.SaveChangesAsync(Cancellation);
        }

        var memberUser = StaticCurrentUser.Member(member.Id);
        var guard = new AccessGuard(memberUser, dataSource);

        // Batched AccessGuard checks:
        await guard.EnsureCanWriteManyAsync(
            [ResourceAccess.TargetOf(taskAllowed), ResourceAccess.TargetOf(ownAppt)],
            AccessOperation.Modify, cancellationToken: Cancellation);

        // Invisible foreign row -> 404 on Modify, 403 on Reassign/Create.
        await Should.ThrowAsync<RecordNotFoundException>(() => guard.EnsureCanWriteManyAsync(
            [ResourceAccess.TargetOf(taskAllowed), ResourceAccess.TargetOf(taskForeign)],
            AccessOperation.Modify, cancellationToken: Cancellation));

        await Should.ThrowAsync<AccessDeniedException>(() => guard.EnsureCanWriteManyAsync(
            [ResourceAccess.TargetOf(taskAllowed), ResourceAccess.TargetOf(taskForeign)],
            AccessOperation.Reassign, cancellationToken: Cancellation));

        // 404-before-403 precedence: mixed visible other-user appointment (403) + invisible foreign-project appointment (404) -> 404!
        await Should.ThrowAsync<RecordNotFoundException>(() => guard.EnsureCanWriteManyAsync(
            [ResourceAccess.TargetOf(otherApptAllowedProject), ResourceAccess.TargetOf(otherApptForeignProject)],
            AccessOperation.Modify, cancellationToken: Cancellation));

        // Visible other-user appointment in member's project -> 403!
        await Should.ThrowAsync<AccessDeniedException>(() => guard.EnsureCanWriteManyAsync(
            [ResourceAccess.TargetOf(ownAppt), ResourceAccess.TargetOf(otherApptAllowedProject)],
            AccessOperation.Modify, cancellationToken: Cancellation));

        // Repository paths with real AccessGuard:
        await using var conn = await dataSource.OpenConnectionAsync(Cancellation);
        var apptRepo = new DapperRepository<Appointment>(conn, () => null, "Appointments", memberUser, guard);
        var orgRepo = new DapperRepository<Organization>(conn, () => null, "Organizations", memberUser, guard);
        var projectRepo = new ProjectRepository(conn, memberUser, guard);

        // Non-admin cannot modify Reference catalog entity -> 403.
        await Should.ThrowAsync<AccessDeniedException>(() => orgRepo.RemoveManyAsync([org.Id], Cancellation));
        // Non-admin cannot remove another user's appointment in their own project -> 403.
        await Should.ThrowAsync<AccessDeniedException>(() => apptRepo.RemoveManyAsync([ownAppt.Id, otherApptAllowedProject.Id], Cancellation));
        // Non-admin removing invisible foreign appointment -> false (404).
        (await apptRepo.RemoveManyAsync([otherApptForeignProject.Id], Cancellation)).ShouldBeFalse();
        // Non-admin removing and restoring own appointment succeeds.
        (await apptRepo.RemoveManyAsync([ownAppt.Id], Cancellation)).ShouldBeTrue();
        (await apptRepo.RestoreManyAsync([ownAppt.Id], Cancellation)).ShouldBeTrue();

        // Non-admin updating own project succeeds; updating foreign project returns NotFound (404).
        Project.Update(projectAllowed, "Allowed Project Updated", org.Id);
        (await projectRepo.UpdateAsync(projectAllowed, Cancellation)).ShouldBeTrue();
        Project.Update(projectForeign, "Hacked", org.Id);
        (await projectRepo.UpdateAsync(projectForeign, Cancellation)).ShouldBeFalse();

        // Non-admin restoring a soft-deleted Project they belong to works (deferred post-UPDATE auth via EnsureCanWriteManyAsync).
        var emptyProject = Project.Create("Empty Member Project", org.Id);
        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.Add(emptyProject);
            await db.SaveChangesAsync(Cancellation);
            db.Add(UserProject.Create(member.Id, emptyProject.Id));
            await db.SaveChangesAsync(Cancellation);
        }
        (await projectRepo.RemoveManyAsync([emptyProject.Id], Cancellation)).ShouldBeTrue();
        (await projectRepo.RestoreManyAsync([emptyProject.Id], Cancellation)).ShouldBeTrue();

        // AccessGuardInterceptor batches multi-row EF Core SaveChangesAsync into ONE EnsureCanWriteManyAsync call.
        var spyGuard = new CountingAccessGuard(guard);
        var interceptor = new AccessGuardInterceptor(spyGuard);
        await using (var memberDb = new ApplicationDbContext(dataSource, interceptor, memberUser))
        {
            for (var i = 0; i < 5; i++)
                memberDb.Appointments.Add(Appointment.Create($"Batch {i}", now.AddMinutes(i), 1, taskAllowed.Id, member.Id));
            await memberDb.SaveChangesAsync(Cancellation);
        }

        spyGuard.SingleCallCount.ShouldBe(0, "AccessGuardInterceptor must batch saves via EnsureCanWriteManyAsync");
        spyGuard.ManyCallCount.ShouldBe(1, "five added rows in one SaveChangesAsync must produce one batched Create guard call");
    }

    [Fact]
    public async Task TokenSessionValidator_SingleRoundTrip_PreservesValidationAndInvalidationSemantics()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.Database.MigrateAsync(Cancellation);

        var user = User.Create("Admin User", "admin@cpnucleo.test", new PasswordHash("pw-hash", "pw-salt"));
        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.Users.Add(user);
            await db.SaveChangesAsync(Cancellation);
        }

        var sid = "sid-" + Guid.NewGuid().ToString("N");
        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using (var conn = await dataSource.OpenConnectionAsync(Cancellation))
        {
            await conn.ExecuteAsync(
                """INSERT INTO "IdentitySessions" ("Id", "UserId", "StartedAt", "EndedAt") VALUES (@Id, @UserId, now(), NULL)""",
                new { Id = sid, UserId = user.Id });
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AdminLogins.ConfigurationKey] = "admin@cpnucleo.test",
                ["Auth:SessionValidationCacheSeconds"] = "30"
            })
            .Build();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var validator = new TokenSessionValidator(dataSource, config, cache);
        var validStamp = SecurityStamp.Compute(user);

        var adminPrincipal = BuildPrincipal(user.Id, validStamp, sid, isAdmin: true);
        var servicePrincipal = BuildPrincipal(user.Id, validStamp, sessionId: null, isAdmin: false);
        var staleStampPrincipal = BuildPrincipal(user.Id, "wrong-stamp", sid, isAdmin: false);

        // Cold cache: combined single query validates active user + live session.
        (await validator.ValidateAsync(adminPrincipal, Cancellation)).ShouldBeNull();
        // Service token without sid validates user without requiring IdentitySessions row.
        (await validator.ValidateAsync(servicePrincipal, Cancellation)).ShouldBeNull();
        // Stale security stamp fails immediately.
        (await validator.ValidateAsync(staleStampPrincipal, bypassCache: true, Cancellation))
            .ShouldBe("The account credentials changed; sign in again.");

        // End session in DB: cached call still passes until bypassCache or InvalidateSession.
        await using (var conn = await dataSource.OpenConnectionAsync(Cancellation))
        {
            await conn.ExecuteAsync(
                """UPDATE "IdentitySessions" SET "EndedAt" = now() WHERE "Id" = @Id""",
                new { Id = sid });
        }

        (await validator.ValidateAsync(adminPrincipal, bypassCache: true, Cancellation))
            .ShouldBe("The session was signed out; sign in again.");

        validator.InvalidateSession(sid);
        (await validator.ValidateAsync(adminPrincipal, Cancellation))
            .ShouldBe("The session was signed out; sign in again.");

        // Revoked admin claim check.
        var nonAdminConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AdminLogins.ConfigurationKey] = "someone-else@cpnucleo.test",
                ["Auth:SessionValidationCacheSeconds"] = "0"
            })
            .Build();
        var revokedAdminValidator = new TokenSessionValidator(dataSource, nonAdminConfig, cache);
        (await revokedAdminValidator.ValidateAsync(adminPrincipal, Cancellation))
            .ShouldBe("Administrator access was revoked.");

        // Deactivated account fails on bypassCache / after InvalidateUser.
        await using (var conn = await dataSource.OpenConnectionAsync(Cancellation))
        {
            await conn.ExecuteAsync(
                """UPDATE "Users" SET "Active" = false, "DeletedAt" = now() WHERE "Id" = @Id""",
                new { Id = user.Id });
        }

        (await validator.ValidateAsync(adminPrincipal, bypassCache: true, Cancellation))
            .ShouldBe("The account is inactive or no longer exists.");
    }

    [Fact]
    public async Task ExplainPlans_UseSemiJoinWithoutSubPlan_SortIndex_AndActiveRowCounts()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using (var db = IsolatedDatabase.Context(connectionString))
            await db.Database.MigrateAsync(Cancellation);

        var org = Organization.Create("Org", "Desc");
        var project = Project.Create("Project", org.Id);
        var workflow = Workflow.Create("Backlog", 1);
        var type = AssignmentType.Create("Feature");
        var user = User.Create("Member", "member@cpnucleo.test", new PasswordHash("h", "s"));
        var now = DateTime.UtcNow;

        await using (var db = IsolatedDatabase.Context(connectionString))
        {
            db.AddRange(org, project, workflow, type, user);
            await db.SaveChangesAsync(Cancellation);
            db.Add(UserProject.Create(user.Id, project.Id));
            for (var i = 0; i < 100; i++)
                db.Add(Assignment.Create($"Task {i:D4}", "Desc", now, now.AddHours(2), 2, project.Id, workflow.Id, user.Id, type.Id));
            await db.SaveChangesAsync(Cancellation);
        }

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using var conn = await dataSource.OpenConnectionAsync(Cancellation);
        await conn.ExecuteAsync("""ANALYZE "Assignments"; ANALYZE "UserProjects"; ANALYZE "ActiveRowCounts";""");
        await conn.ExecuteAsync("SET enable_seqscan = off;");

        // 1. Non-admin Dapper AccessSql predicate must pull up into a Semi Join with zero SubPlan.
        var memberVisibility = AccessSql.ReadPredicate(typeof(Assignment), hasFullAccess: false);
        var dapperPlanLines = (await conn.QueryAsync<string>(
            $"""
            EXPLAIN (COSTS OFF)
            SELECT * FROM "Assignments"
            WHERE "Active" = true{memberVisibility}
            ORDER BY "Name" ASC, "Id" ASC
            OFFSET 0 LIMIT 20
            """,
            new { AccessUserId = user.Id })).ToArray();
        var dapperPlan = string.Join('\n', dapperPlanLines);
        dapperPlan.ShouldNotContain("SubPlan", Case.Insensitive, "omitting @AccessAll OR must allow pull_up_sublinks");
        dapperPlan.ShouldContain("IX_UserProjects_Membership");
        (dapperPlan.Contains("Semi Join", StringComparison.OrdinalIgnoreCase)
            || dapperPlan.Contains("Nested Loop", StringComparison.OrdinalIgnoreCase)
            || dapperPlan.Contains("Hash Join", StringComparison.OrdinalIgnoreCase)
            || dapperPlan.Contains("Merge Join", StringComparison.OrdinalIgnoreCase))
            .ShouldBeTrue($"Expected pulled-up join plan, got:\n{dapperPlan}");

        // 2. Non-admin EF Core query filter must also pull up without a SubPlan.
        var interceptor = new AccessGuardInterceptor(new AccessGuard(StaticCurrentUser.Member(user.Id), dataSource));
        await using (var memberDb = new ApplicationDbContext(dataSource, interceptor, StaticCurrentUser.Member(user.Id)))
        {
            var efSql = memberDb.Assignments.OrderBy(a => a.Name).ThenBy(a => a.Id).Take(20).ToQueryString();
            efSql.ShouldNotContain(" OR ", Case.Insensitive);
        }

        // 3. Full-access alphabetical sort must use IX_Assignments_Name_Id_Active.
        var sortPlanLines = (await conn.QueryAsync<string>(
            """
            EXPLAIN (COSTS OFF)
            SELECT * FROM "Assignments"
            WHERE "Active" = true
            ORDER BY "Name" ASC, "Id" ASC
            OFFSET 0 LIMIT 20
            """)).ToArray();
        string.Join('\n', sortPlanLines).ShouldContain("IX_Assignments_Name_Id_Active");

        // 4. Unfiltered full-access count must hit PK_ActiveRowCounts instead of scanning Assignments.
        var countPlanLines = (await conn.QueryAsync<string>(
            """
            EXPLAIN (COSTS OFF)
            SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = 'Assignments'
            """)).ToArray();
        var countPlan = string.Join('\n', countPlanLines);
        countPlan.ShouldContain("PK_ActiveRowCounts");
        countPlan.ShouldNotContain("on \"Assignments\"");
        countPlan.ShouldNotContain("IX_Assignments");
    }

    private static async Task AssertAllActiveRowCountsExactAsync(NpgsqlConnection conn)
    {
        foreach (var table in PerformanceIndexesAndRowCounts.EntityTables)
        {
            var expected = await conn.ExecuteScalarAsync<int>($"""SELECT count(*)::int FROM "{table}" WHERE "Active" """);
            var actual = await conn.ExecuteScalarAsync<int>(
                """SELECT COALESCE(SUM("ActiveCount"), 0)::int FROM "ActiveRowCounts" WHERE "TableName" = @Table""",
                new { Table = table });
            actual.ShouldBe(expected, $"ActiveRowCounts mismatch for table {table}");
        }
    }

    private static ClaimsPrincipal BuildPrincipal(Guid userId, string stamp, string? sessionId, bool isAdmin)
    {
        var claims = new List<Claim>
        {
            new(CpnucleoClaimTypes.Subject, userId.ToString()),
            new(CpnucleoClaimTypes.SecurityStamp, stamp)
        };
        if (sessionId is not null)
            claims.Add(new Claim(TokenSessionValidator.SessionIdClaimType, sessionId));
        if (isAdmin)
            claims.Add(new Claim(CpnucleoClaimTypes.Admin, "true"));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
    }

    private sealed class CountingAccessGuard(IAccessGuard inner) : IAccessGuard
    {
        public int SingleCallCount { get; private set; }
        public int ManyCallCount { get; private set; }

        public Task EnsureCanWriteAsync(AccessTarget target, AccessOperation operation, DatabaseSession? session = null, CancellationToken cancellationToken = default)
        {
            SingleCallCount++;
            return inner.EnsureCanWriteAsync(target, operation, session, cancellationToken);
        }

        public Task EnsureCanWriteManyAsync(IReadOnlyCollection<AccessTarget> targets, AccessOperation operation, DatabaseSession? session = null, CancellationToken cancellationToken = default)
        {
            ManyCallCount++;
            return inner.EnsureCanWriteManyAsync(targets, operation, session, cancellationToken);
        }
    }
}
