namespace Architecture.Tests;

public class FakeDataSeedingTests
{
    [Fact]
    public void DemoCredentialsPrefill_ShouldBeOptInBuildConfigurationOnly()
    {
        var loginForm = RepoPaths.Read("src/WebClient/src/components/LoginForm.astro");
        var loginPage = RepoPaths.Read("src/WebClient/src/pages/login.astro");
        var webClientConfig = RepoPaths.Read("src/WebClient/src/lib/config.ts");
        var webClientDockerfile = RepoPaths.Read("src/WebClient/Dockerfile");
        var releaseWorkflow = RepoPaths.Read(".github/workflows/main-release.yml");
        var prodCompose = RepoPaths.Read("compose.prod.yaml");

        foreach (var source in new[] { loginForm, loginPage, webClientConfig })
        {
            source.Should().NotContain("demo@cpnucleo.local");
            source.Should().NotContain("CpnucleoDemo2026!");
            source.Should().NotContain("LocalLearning@123");
        }

        loginForm.Should().NotContain("DEMO_PASSWORD");
        loginPage.Should().NotContain("DEMO_PASSWORD");
        loginForm.Should().NotContain("value=", "credentials must only be prefilled from build configuration at runtime");
        webClientConfig.Should().Contain("import.meta.env.PUBLIC_DEMO_LOGIN");
        webClientConfig.Should().Contain("import.meta.env.PUBLIC_DEMO_PASSWORD");

        webClientDockerfile.Should().MatchRegex(@"(?m)^ARG PUBLIC_DEMO_LOGIN=\s*$");
        webClientDockerfile.Should().MatchRegex(@"(?m)^ARG PUBLIC_DEMO_PASSWORD=\s*$");
        var runtimeStage = webClientDockerfile[webClientDockerfile.IndexOf(" AS runtime", StringComparison.Ordinal)..];
        runtimeStage.Should().NotContain("PUBLIC_DEMO_");

        releaseWorkflow.Split("PUBLIC_DEMO_LOGIN=demo@cpnucleo.local").Length.Should().Be(3, "both amd64 and arm64 showcase builds set PUBLIC_DEMO_LOGIN");
        releaseWorkflow.Split("PUBLIC_DEMO_PASSWORD=CpnucleoDemo2026!").Length.Should().Be(3, "both amd64 and arm64 showcase builds set PUBLIC_DEMO_PASSWORD");

        prodCompose.Should().NotContain("PUBLIC_DEMO_LOGIN");
        prodCompose.Should().NotContain("PUBLIC_DEMO_PASSWORD");
    }

    [Fact]
    public void FakeDataSeed_ShouldCleanDependentTablesBeforeCopyingNewFakeRows()
    {
        var fakeData = RepoPaths.Read("src/Infrastructure.Seeding/FakeData.cs");
        var resetIndex = fakeData.IndexOf("AppendDatabaseResetAndDefaultUserSql(sb, defaultDemoPasswordHash)", StringComparison.Ordinal);
        var firstCopyIndex = fakeData.IndexOf("COPY \"Organizations\"", StringComparison.Ordinal);

        resetIndex.Should().BeGreaterThanOrEqualTo(0);
        firstCopyIndex.Should().BeGreaterThan(resetIndex, "the database must be cleaned before fake seed rows are copied");
        fakeData.Should().Contain("TRUNCATE TABLE");
        fakeData.Should().Contain("\"Appointments\"");
        fakeData.Should().Contain("\"AssignmentImpediments\"");
        fakeData.Should().Contain("\"UserAssignments\"");
        fakeData.Should().Contain("\"Assignments\"");
        fakeData.Should().Contain("\"UserProjects\"");
        fakeData.Should().Contain("\"Projects\"");
        fakeData.Should().Contain("\"Organizations\"");
        fakeData.Should().Contain("\"Workflows\"");
        fakeData.Should().Contain("\"AssignmentTypes\"");
        fakeData.Should().Contain("UserProject.Create(DefaultDemoUserId, project.Id)");
        fakeData.Should().Contain("PickProjectForOrganization(Projects, userOrganizationIds[user.Id], random)");
        fakeData.Should().Contain("PickUserForOrganization(Users, userOrganizationIds, organizationId, random)");
        fakeData.Should().Contain("PickUserForOrganization(Users, userOrganizationIds, assignmentOrganizationIds[assignment.Id], random)");
    }

    [Fact]
    public void ProductionCsvSeeder_ShouldUseCanonicalFakeDataCountsAndRemainExplicitlyOptIn()
    {
        var importer = RepoPaths.Read("src/Infrastructure.Seeding/FakeDataCsvImporter.cs");
        var seedProgram = RepoPaths.Read("src/SeedTool/Program.cs");
        var webApiProgram = RepoPaths.Read("src/WebApi/Program.cs");
        var compose = RepoPaths.Read("compose.prod.yaml");

        importer.Should().Contain("private const int OrganizationCount = 686");
        importer.Should().Contain("private const int ProjectCount = 1_258");
        importer.Should().Contain("private const int UserCount = 11_154");
        importer.Should().Contain("private const int AssignmentCount = 464_587");
        importer.Should().Contain("private const int UserAssignmentCount = 363_554");
        importer.Should().Contain("private const int AppointmentCount = 489_571");
        importer.Should().NotContain("faker.Random.Bool()");
        importer.Should().Contain("FROM STDIN WITH (FORMAT CSV)");
        importer.Should().Contain("__FakeDataCsvImports");
        importer.Should().Contain("TRUNCATE TABLE");
        importer.Should().Contain("DefaultDemoLogin = AdminLogins.DefaultLogin");
        Infrastructure.Security.AdminLogins.DefaultLogin.Should().Be("demo@cpnucleo.local");
        importer.Should().Contain("DemoPasswordEnvironmentVariable");
        importer.Should().Contain("Environment.GetEnvironmentVariable(DemoPasswordEnvironmentVariable)");
        importer.Should().NotContain("DefaultDemoPassword");
        importer.Should().Contain("DefaultDemoUserId");
        importer.Should().Contain("ImportUserProjectsAsync(connection, userIds, projectIds, projectOrganizationIds, projectOrganizationIndexMap, userOrganizationIds");
        importer.Should().Contain("ImportAssignmentsAsync(connection, assignmentIds, projectIds, projectOrganizationIds, workflowIds, userIds, userOrganizationIds, userOrganizationIndexMap");
        importer.Should().Contain("ImportUserAssignmentsAsync(connection, userIds, userOrganizationIndexMap, assignmentIds, assignmentOrganizationIds");
        importer.Should().Contain("ImportAppointmentsAsync(connection, assignmentIds, assignmentOrganizationIds, userIds, userOrganizationIndexMap");
        importer.Should().Contain("DefaultDemoUserId, projectId");
        importer.Should().Contain("PickProjectForOrganization(projectIds, projectOrganizationIndexMap, userOrganizationId");
        importer.Should().Contain("PickUserForOrganization(userIds, userOrganizationIndexMap, assignmentOrganizationId");

        seedProgram.Should().Contain("--import-fakedata-csv");
        seedProgram.Should().Contain("--run-fake-data-csv-import");
        seedProgram.Should().Contain("disabled in Production");
        seedProgram.Should().NotContain("FakeDataCsvImporter:AllowProduction", "the destructive importer has no production override");
        seedProgram.Should().Contain("FakeDataCsvImporter.RunAsync");

        webApiProgram.Should().NotContain("--seed-lab", "seeding lives in SeedTool, never in WebApi");
        webApiProgram.Should().NotContain("--reset-lab", "seeding lives in SeedTool, never in WebApi");
        webApiProgram.Should().NotContain("--run-fake-data-csv-import", "seeding lives in SeedTool, never in WebApi");
        webApiProgram.Should().NotContain("--generate-legacy-fake-data", "seeding lives in SeedTool, never in WebApi");
        webApiProgram.Should().NotContain("FakeDataCsvImporter");

        compose.Should().NotContain("seed-csv-cpnucleo:");
        compose.Should().NotContain("command: [\"--run-fake-data-csv-import\"]");
    }

    [Fact]
    public void DemoWorkspaceNames_ShouldBeOneScriptSharedByEveryDemoDataPath()
    {
        var script = RepoPaths.Read("src/Infrastructure/Common/Helpers/DemoWorkspaceNames.sql");
        var legacyInitScript = RepoPaths.Read("docker-entrypoint-initdb.d/004-demo-workspace-names.sql");
        var project = RepoPaths.Read("src/Infrastructure/Infrastructure.csproj");
        var importer = RepoPaths.Read("src/Infrastructure.Seeding/FakeDataCsvImporter.cs");
        var operatorScript = RepoPaths.Read("scripts/apply-demo-workspace-names.sh");
        var productionCompose = RepoPaths.Read("compose.prod.yaml");

        legacyInitScript.Should().Be(script, "the legacy compose.yaml init directory runs a copy of the shared script");
        project.Should().Contain("<EmbeddedResource Include=\"Common\\Helpers\\DemoWorkspaceNames.sql\"");
        importer.Should().NotContain("fake-data-csv-v3-", "databases seeded before the workspace names must be able to reseed");
        var lastImport = importer.IndexOf("await ImportAppointmentsAsync(", StringComparison.Ordinal);
        var rename = importer.IndexOf("await DemoWorkspaceNames.ApplyAsync(connection, transaction", StringComparison.Ordinal);
        var triggersBack = importer.IndexOf("SetRelationshipTriggersAsync(connection, enabled: true", StringComparison.Ordinal);
        rename.Should().BeGreaterThan(lastImport, "the rename needs every generated row");
        triggersBack.Should().BeGreaterThan(rename, "the rename runs inside the import transaction");
        operatorScript.Should().Contain("ROLLBACK", "the operator script dry-runs unless --apply is given");
        var configsStart = productionCompose.IndexOf("\nconfigs:", StringComparison.Ordinal);
        configsStart.Should().BeGreaterThan(0);
        productionCompose[..configsStart].Should().NotContain("demo-workspace-names", "production never mounts 004-demo-workspace-names.sql");
        productionCompose.Should().NotContain("init_demo_workspace_names", "production never inlines 004-demo-workspace-names.sql");
    }
}
