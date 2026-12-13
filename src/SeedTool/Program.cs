using Infrastructure.Common.Context;
using Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var envName = NonEmptyEnv("DOTNET_ENVIRONMENT") ?? NonEmptyEnv("ASPNETCORE_ENVIRONMENT");
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    EnvironmentName = envName
});

if (args.Contains("--seed-lab", StringComparer.OrdinalIgnoreCase)
    || args.Contains("--reset-lab", StringComparer.OrdinalIgnoreCase))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Lab seeding/reset is available only in Development.");
    }

    var connectionString = RequireConnectionString(builder.Configuration);
    await using var database = new ApplicationDbContext(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options);

    if (args.Contains("--reset-lab", StringComparer.OrdinalIgnoreCase))
    {
        await database.Database.EnsureDeletedAsync();
    }

    await database.Database.MigrateAsync();
    await LabSeeder.SeedAsync(
        database,
        builder.Configuration["Seed:Profile"] ?? "tiny",
        builder.Configuration["CPNUCLEO_DEMO_PASSWORD"] ?? "LocalLearning@123");
    return 0;
}

if (args.Contains("--import-fakedata-csv", StringComparer.OrdinalIgnoreCase)
    || args.Contains("--run-fake-data-csv-import", StringComparer.OrdinalIgnoreCase))
{
    // The importer truncates every table before loading the demo dataset. It never runs in Production.
    if (builder.Environment.IsProduction())
    {
        throw new InvalidOperationException("The FakeData CSV import truncates all data and is disabled in Production.");
    }

    await FakeDataCsvImporter.RunAsync(
        RequireConnectionString(builder.Configuration),
        new ConsoleSeedLogger("FakeDataCsvImporter"));
    return 0;
}

if (args.Contains("--create-fakedata-sql-csv", StringComparer.OrdinalIgnoreCase)
    || args.Contains("--generate-legacy-fake-data", StringComparer.OrdinalIgnoreCase))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Legacy fake data generation is available only in Development.");
    }

    FakeDataHelper.CreateSqlCsvDumpFile();
    Console.WriteLine("Generated dml-data/*.csv and the COPY script. Move them into docker-entrypoint-initdb.d for the legacy compose.yaml dataset.");
    return 0;
}

Console.Error.WriteLine("Usage: SeedTool [--seed-lab | --reset-lab | --import-fakedata-csv | --create-fakedata-sql-csv]");
return 1;

static string RequireConnectionString(IConfiguration configuration)
{
    var connectionString = configuration["DB_CONNECTION_STRING"];
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("DB_CONNECTION_STRING configuration is missing.");
    }

    return connectionString;
}

static string? NonEmptyEnv(string name) =>
    Environment.GetEnvironmentVariable(name) is { } value && !string.IsNullOrWhiteSpace(value)
        ? value
        : null;
