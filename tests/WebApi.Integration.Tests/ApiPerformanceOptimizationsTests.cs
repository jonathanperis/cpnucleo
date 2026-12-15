using Domain.Common;
using Domain.Common.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.UoW;
using GrpcServer.Contracts.Commands.User;
using GrpcServer.Handlers.User;
using IdentityApi.Middlewares;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.Integration.Tests;

/// <summary>
/// Standalone tests for gRPC UpdateUserHandler password-hashing transaction ordering,
/// IdentityApi ElapsedTimeMiddleware logging behavior, and OpenTelemetry trace-ratio configuration.
/// </summary>
public class ApiPerformanceOptimizationsTests
{
    [Fact]
    public async Task UpdateUserHandler_HashesPasswordBeforeOpeningTransaction()
    {
        var userId = Guid.CreateVersion7();
        var existingUser = User.Create("Original", "original@cpnucleo.local", new PasswordHash("old-hash", ""), userId);
        var events = new List<string>();

        var repository = new TrackingUserRepository(existingUser, events);
        var unitOfWork = new TrackingUnitOfWork(repository, events);
        var hasher = new TrackingPasswordHasher(events);
        var handler = new UpdateUserHandler(unitOfWork, NullLogger<UpdateUserHandler>.Instance, hasher);

        var result = await handler.ExecuteAsync(
            new UpdateUserCommand { Id = userId, Name = "Updated", Login = "original@cpnucleo.local", Password = "Updated@123" },
            TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        existingUser.Password.ShouldBe("$argon2id$hashed");
        events.ShouldBe(["hash", "begin-tx", "get-by-id", "update", "commit"]);
    }

    [Fact]
    public async Task UpdateUserHandler_SkipsHashing_WhenPasswordIsEmptyOrIdIsEmpty()
    {
        var userId = Guid.CreateVersion7();
        var existingUser = User.Create("Original", "original@cpnucleo.local", new PasswordHash("old-hash", ""), userId);
        var events = new List<string>();

        var repository = new TrackingUserRepository(existingUser, events);
        var unitOfWork = new TrackingUnitOfWork(repository, events);
        var hasher = new TrackingPasswordHasher(events);
        var handler = new UpdateUserHandler(unitOfWork, NullLogger<UpdateUserHandler>.Instance, hasher);

        var keepPasswordResult = await handler.ExecuteAsync(
            new UpdateUserCommand { Id = userId, Name = "Renamed", Login = "original@cpnucleo.local", Password = "" },
            TestContext.Current.CancellationToken);
        keepPasswordResult.Success.ShouldBeTrue();
        existingUser.Password.ShouldBe("old-hash");
        events.ShouldNotContain("hash");

        events.Clear();
        var emptyIdResult = await handler.ExecuteAsync(
            new UpdateUserCommand { Id = Guid.Empty, Name = "Missing", Login = "missing@cpnucleo.local", Password = "Updated@123" },
            TestContext.Current.CancellationToken);
        emptyIdResult.Success.ShouldBeFalse();
        events.ShouldNotContain("hash");
    }

    [Fact]
    public async Task UpdateUserHandler_RejectsInvalidPasswordBeforeHashingOrOpeningTransaction()
    {
        var events = new List<string>();
        var repository = new TrackingUserRepository(null, events);
        var unitOfWork = new TrackingUnitOfWork(repository, events);
        var hasher = new TrackingPasswordHasher(events);
        var handler = new UpdateUserHandler(unitOfWork, NullLogger<UpdateUserHandler>.Instance, hasher);

        await Should.ThrowAsync<DomainException>(() => handler.ExecuteAsync(
            new UpdateUserCommand { Id = Guid.CreateVersion7(), Name = "Valid", Login = "valid@cpnucleo.local", Password = "   " },
            TestContext.Current.CancellationToken));

        events.ShouldBeEmpty();
    }

    [Fact]
    public async Task IdentityElapsedTimeMiddleware_RecordsElapsedTimeAndLogsOnlyAtDebug()
    {
        var infoLogger = new RecordingLogger<ElapsedTimeMiddleware>(LogLevel.Information);
        var infoMiddleware = new ElapsedTimeMiddleware(_ => Task.CompletedTask, infoLogger);
        var infoContext = new DefaultHttpContext();
        infoContext.Request.Method = "POST";
        infoContext.Request.Path = "/api/account/login";

        await infoMiddleware.InvokeAsync(infoContext);

        infoContext.Items["ElapsedTime"].ShouldBeOfType<double>().ShouldBeGreaterThanOrEqualTo(0);
        infoLogger.Entries.ShouldBeEmpty();

        var debugLogger = new RecordingLogger<ElapsedTimeMiddleware>(LogLevel.Debug);
        var debugMiddleware = new ElapsedTimeMiddleware(_ => Task.CompletedTask, debugLogger);
        var debugContext = new DefaultHttpContext();
        debugContext.Request.Method = "POST\r\n";
        debugContext.Request.Path = "/api/account/login";

        await debugMiddleware.InvokeAsync(debugContext);

        debugLogger.Entries.Count.ShouldBe(2);
        debugLogger.Entries.ShouldAllBe(entry => entry.Level == LogLevel.Debug);
        debugLogger.Entries[0].Message.ShouldBe("Request POST /api/account/login starting.");
    }

    [Fact]
    public void OpenTelemetryConfiguration_SupportsTraceSampleRatioAcrossAllHosts()
    {
        static WebApplicationBuilder CreateBuilder(string? ratio)
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OTEL_TRACES_SAMPLER"] = "",
                ["OpenTelemetry:TraceSampleRatio"] = ratio
            });
            return builder;
        }

        Should.NotThrow(() => WebApi.ServiceExtensions.ConfigureOpenTelemetryOptions.ConfigureOpenTelemetry(CreateBuilder("0.25")));
        Should.NotThrow(() => IdentityApi.ServiceExtensions.ConfigureOpenTelemetryOptions.ConfigureOpenTelemetry(CreateBuilder("0.1")));
        Should.NotThrow(() => GrpcServer.ServiceExtensions.ConfigureOpenTelemetryOptions.ConfigureOpenTelemetry(CreateBuilder("0.5")));
        Should.NotThrow(() => WebApi.ServiceExtensions.ConfigureOpenTelemetryOptions.ConfigureOpenTelemetry(CreateBuilder(null)));
    }

    private sealed class TrackingPasswordHasher(List<string> events) : IPasswordHasher
    {
        public PasswordHash Hash(string? password)
        {
            events.Add("hash");
            return new PasswordHash("$argon2id$hashed", string.Empty);
        }

        public bool Verify(string? password, string? hash) => false;
    }

    private sealed class TrackingUnitOfWork(IRepository<User> userRepository, List<string> events) : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            events.Add("begin-tx");
            return Task.CompletedTask;
        }

        public IRepository<T> GetRepository<T>() where T : BaseEntity =>
            userRepository as IRepository<T>
            ?? throw new InvalidOperationException($"Unexpected repository type {typeof(T).Name}.");

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            events.Add("commit");
            return Task.CompletedTask;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            events.Add("rollback");
            return Task.CompletedTask;
        }

        public void Dispose() { }
    }

    private sealed class TrackingUserRepository(User? user, List<string> events) : IRepository<User>
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            events.Add("get-by-id");
            return Task.FromResult(user is not null && user.Id == id ? user : null);
        }

        public Task<bool> UpdateAsync(User? entity, CancellationToken cancellationToken = default)
        {
            events.Add("update");
            return Task.FromResult(entity is not null);
        }

        public Task<PaginatedResult<User?>> GetAllAsync(PaginationParams pagination, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<Guid> AddAsync(User? entity, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<UpdateOutcome> UpdateIfVersionAsync(User entity, DateTime expectedVersion, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> RemoveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> RestoreManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class RecordingLogger<T>(LogLevel minimumLevel) : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= minimumLevel;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }
}
