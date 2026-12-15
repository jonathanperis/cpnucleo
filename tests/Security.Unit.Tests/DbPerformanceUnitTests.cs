using System.Reflection;
using Application.Common.Security;
using Domain.Common;
using Domain.Common.Security;
using Domain.Entities;
using FakeItEasy;
using Infrastructure;
using Infrastructure.Common.Context;
using Infrastructure.Migrations;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Security.Unit.Tests;

public class DbPerformanceUnitTests
{
    private const string DummyConnectionString =
        "Host=localhost;Database=cpnucleo_unit_test_unused;Username=postgres;Password=postgres";

    private static readonly Type[] PersistedEntityTypes =
    [
        typeof(Organization), typeof(Project), typeof(Workflow), typeof(AssignmentType),
        typeof(Impediment), typeof(User), typeof(Assignment), typeof(Appointment),
        typeof(AssignmentImpediment), typeof(UserAssignment), typeof(UserProject)
    ];

    [Test]
    public void AccessSql_ReadAndRestorePredicates_BranchOnFullAccessWithoutOrSubLink()
    {
        foreach (var entityType in PersistedEntityTypes)
        {
            AccessSql.ReadPredicate(entityType, hasFullAccess: true).ShouldBeEmpty(entityType.Name);
            AccessSql.RestorePredicate(entityType, $"{entityType.Name}s", hasFullAccess: true).ShouldBeEmpty(entityType.Name);

            var memberRead = AccessSql.ReadPredicate(entityType, hasFullAccess: false);
            var memberRestore = AccessSql.RestorePredicate(entityType, "Projects", hasFullAccess: false);

            memberRead.ShouldNotContain("@AccessAll", Case.Insensitive, entityType.Name);
            memberRead.ShouldNotContain(" OR ", Case.Insensitive, entityType.Name);
            memberRestore.ShouldNotContain("@AccessAll", Case.Insensitive, entityType.Name);

            var kind = ResourceAccess.KindOf(entityType);
            if (kind == ResourceAccessKind.Reference)
            {
                memberRead.ShouldBeEmpty(entityType.Name);
                memberRestore.ShouldBeEmpty(entityType.Name);
            }
            else
            {
                memberRead.ShouldContain("@AccessUserId");
                if (kind is ResourceAccessKind.Project or ResourceAccessKind.ProjectScoped or ResourceAccessKind.AssignmentScoped)
                    memberRead.ShouldContain("IN (SELECT ");
            }
        }

        var projectRestore = AccessSql.RestorePredicate(typeof(Project), "Projects", hasFullAccess: false);
        projectRestore.ShouldContain("""up."DeletedAt" = "Projects"."DeletedAt")""");
        projectRestore.ShouldNotContain("@AccessAll");
    }

    [Test]
    public async Task ApplicationDbContext_CachesExactlyTwoModels_SharesOneServiceProvider_AndOmitsOrSubLinks()
    {
        await using var dataSource = NpgsqlDataSource.Create(DummyConnectionString);
        var interceptor = new AccessGuardInterceptor(A.Fake<IAccessGuard>());

        var models = new HashSet<IModel>(ReferenceEqualityComparer.Instance);
        var modelSources = new HashSet<IModelSource>(ReferenceEqualityComparer.Instance);
        IModel? adminModel = null;
        IModel? memberModel = null;

        for (var i = 0; i < 20; i++)
        {
            ICurrentUser caller = (i % 4) switch
            {
                0 => StaticCurrentUser.System,
                1 => StaticCurrentUser.Administrator(Guid.NewGuid()),
                _ => StaticCurrentUser.Member(Guid.NewGuid())
            };

            await using var db = new ApplicationDbContext(dataSource, interceptor, caller);
            var model = db.Model;
            models.Add(model);
            modelSources.Add(db.GetService<IModelSource>());

            if (caller.HasFullAccess)
            {
                adminModel ??= model;
                model.ShouldBeSameAs(adminModel);
            }
            else
            {
                memberModel ??= model;
                model.ShouldBeSameAs(memberModel);
            }
        }

        models.Count.ShouldBe(2, "full-access and member callers must compile to at most two cached EF Core models");
        modelSources.Count.ShouldBe(1, "shared NpgsqlDataSource and AccessModeModelCacheKeyFactory must not leak EF internal service providers");
        adminModel.ShouldNotBeSameAs(memberModel);

        await using (var adminDb = new ApplicationDbContext(dataSource, interceptor, StaticCurrentUser.System))
        {
            var projectSql = adminDb.Projects.ToQueryString();
            projectSql.ShouldNotContain("EXISTS", Case.Insensitive);
            projectSql.ShouldNotContain(" OR ", Case.Insensitive);
            adminDb.Database.HasPendingModelChanges().ShouldBeFalse("ModelSnapshot must match ApplicationDbContext model");
        }

        await using (var memberDb = new ApplicationDbContext(dataSource, interceptor, StaticCurrentUser.Member(Guid.NewGuid())))
        {
            var projectSql = memberDb.Projects.ToQueryString();
            projectSql.ShouldContain("EXISTS", Case.Insensitive);
            projectSql.ShouldNotContain(" OR ", Case.Insensitive);

            var assignmentSql = memberDb.Assignments.ToQueryString();
            assignmentSql.ShouldContain("EXISTS", Case.Insensitive);
            assignmentSql.ShouldNotContain(" OR ", Case.Insensitive);

            var appointmentSql = memberDb.Appointments.ToQueryString();
            appointmentSql.ShouldContain("EXISTS", Case.Insensitive);
            appointmentSql.ShouldNotContain(" OR ", Case.Insensitive);

            var userSql = memberDb.Users.ToQueryString();
            userSql.ShouldNotContain(" OR ", Case.Insensitive);
        }
    }

    [Test]
    public async Task AddInfrastructure_ApplicationDbContext_ReusesSingletonNpgsqlDataSource()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DB_CONNECTION_STRING"] = DummyConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);

        await using var provider = services.BuildServiceProvider();
        var singletonDataSource = provider.GetRequiredService<NpgsqlDataSource>();

        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var concrete = dbContext.ShouldBeOfType<ApplicationDbContext>();
        var injectedDataSource = typeof(ApplicationDbContext)
            .GetField("_dataSource", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(concrete);

        injectedDataSource.ShouldBeSameAs(singletonDataSource);
    }

    [Test]
    public async Task AccessGuard_EnsureCanWriteManyAsync_EnforcesInMemoryRulesWithoutDb()
    {
        await using var dataSource = NpgsqlDataSource.Create(DummyConnectionString);

        var adminGuard = new AccessGuard(StaticCurrentUser.Administrator(Guid.NewGuid()), dataSource);
        await adminGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Organization)), new AccessTarget(typeof(User))],
            AccessOperation.Modify);

        var memberGuard = new AccessGuard(StaticCurrentUser.Member(Guid.NewGuid()), dataSource);
        await memberGuard.EnsureCanWriteManyAsync([], AccessOperation.Modify);
        await memberGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Project), ProjectId: Guid.NewGuid()), new AccessTarget(typeof(Project), ProjectId: Guid.NewGuid())],
            AccessOperation.Create);

        await Should.ThrowAsync<AccessDeniedException>(() => memberGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Organization)), new AccessTarget(typeof(Workflow))],
            AccessOperation.Modify));

        await Should.ThrowAsync<AccessDeniedException>(() => memberGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(User)), new AccessTarget(typeof(User))],
            AccessOperation.Modify));

        await Should.ThrowAsync<RecordNotFoundException>(() => memberGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Project), ProjectId: Guid.Empty), new AccessTarget(typeof(Project), ProjectId: Guid.NewGuid())],
            AccessOperation.Modify));

        await Should.ThrowAsync<AccessDeniedException>(() => memberGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Assignment), ProjectId: null), new AccessTarget(typeof(Assignment), ProjectId: Guid.NewGuid())],
            AccessOperation.Create));

        var anonymousGuard = new AccessGuard(new StaticCurrentUser(null, false, false), dataSource);
        await Should.ThrowAsync<AccessDeniedException>(() => anonymousGuard.EnsureCanWriteManyAsync(
            [new AccessTarget(typeof(Project), ProjectId: Guid.NewGuid()), new AccessTarget(typeof(Project), ProjectId: Guid.NewGuid())],
            AccessOperation.Create));
    }

    [Test]
    public async Task PerformanceMigration_IsLatestAndCoversAllPersistedTables()
    {
        DatabaseReadinessCheck.LatestMigrationId.ShouldBe("20261215000100_PerformanceIndexesAndRowCounts");

        await using var dataSource = NpgsqlDataSource.Create(DummyConnectionString);
        await using var db = new ApplicationDbContext(dataSource, new AccessGuardInterceptor(A.Fake<IAccessGuard>()), StaticCurrentUser.System);
        var modelTables = db.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .OfType<string>()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        PerformanceIndexesAndRowCounts.EntityTables
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray()
            .ShouldBe(modelTables);
    }
}
