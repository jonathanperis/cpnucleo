using System.Text.Json;
using Dapper;
using Domain.Entities;
using Grpc.Core;
using Grpc.Net.Client;
using GrpcServer.Common.Security;
using GrpcServer.Contracts.Commands.Project;
using GrpcServer.Contracts.Commands.User;
using GrpcServer.Contracts.Commands.Workflow;
using MessagePack;
using MessagePack.Resolvers;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace WebApi.Integration.Tests;

/// <summary>
/// Direct GrpcServer host tests covering health probes, per-address rate limiting
/// (M-15 trailers-only ResourceExhausted), validation/auth parity (M-07, M-11, H-03),
/// and ValidationInterceptor exception mapping (L-16).
/// </summary>
[Collection("Database")]
public class GrpcServerHostTests(WebAppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HealthAndReadinessEndpoints_ReturnHealthy()
    {
        await using var host = app.CreateGrpcFactory();
        using var client = host.CreateClient();

        var healthz = await client.GetAsync("/healthz", Cancellation);
        healthz.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await healthz.Content.ReadAsStringAsync(Cancellation)).ShouldBe("Healthy");

        var readyz = await client.GetAsync("/readyz", Cancellation);
        readyz.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await readyz.Content.ReadAsStringAsync(Cancellation)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task GrpcRateLimit_ReturnsTrailersOnlyResourceExhaustedAndRetryAfter()
    {
        await using var limited = app.CreateGrpcFactory(disableRateLimiting: false);
        using var httpClient = limited.CreateClient();
        using var channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions { HttpHandler = limited.Server.CreateHandler() });
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));

        var method = new Method<byte[], byte[]>(MethodType.Unary, typeof(ListWorkflowsCommand).FullName!, string.Empty,
            Marshallers.Create(bytes => bytes, bytes => bytes), Marshallers.Create(bytes => bytes, bytes => bytes));
        var payload = MessagePackSerializer.Serialize(
            new ListWorkflowsCommand { Pagination = new PaginationParams { PageSize = 1 } },
            MessagePackSerializerOptions.Standard.WithResolver(ContractlessStandardResolver.Instance),
            Cancellation);

        // GrpcServer permits 50 requests/minute plus a queue of 10. If a burst straddles a fixed-window
        // boundary, a second burst inside the new window deterministically exceeds the limit.
        RpcException? rateLimited = null;
        for (var round = 0; round < 2 && rateLimited is null; round++)
        {
            var calls = Enumerable.Range(0, 75)
                .Select(_ => CallListAsync(channel, method, payload, timeout.Token))
                .ToList();
            try
            {
                while (calls.Count > 0 && rateLimited is null)
                {
                    var completed = await Task.WhenAny(calls);
                    calls.Remove(completed);
                    var ex = await completed;
                    if (ex is { StatusCode: StatusCode.ResourceExhausted })
                        rateLimited = ex;
                }
            }
            finally
            {
                if (rateLimited is not null) await timeout.CancelAsync();
                try { await Task.WhenAll(calls); }
                catch (OperationCanceledException) { timeout.IsCancellationRequested.ShouldBeTrue(); }
            }
        }

        rateLimited.ShouldNotBeNull();
        rateLimited.Status.Detail.ShouldContain("Rate limit exceeded");
        rateLimited.Trailers.GetValue("retry-after").ShouldNotBeNullOrWhiteSpace();

        // Health probes stay exempt even while the gRPC quota is exhausted.
        (await httpClient.GetAsync("/healthz", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateAndUpdateProject_EnforceAuthFirstDomainValidationAndConcurrency()
    {
        var graph = await app.CreateGraphAsync(WebAppFixture.Member);

        // M-07: unauthenticated caller with invalid project name is rejected as Unauthenticated, not InvalidArgument.
        var anonError = await Should.ThrowAsync<RpcException>(() =>
            new CreateProjectCommand { Id = Guid.CreateVersion7(), Name = " ", OrganizationId = Guid.Empty }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions((string?)null)));
        anonError.StatusCode.ShouldBe(StatusCode.Unauthenticated);

        // M-07: authenticated caller with invalid name/organization fails with InvalidArgument.
        var badName = await Should.ThrowAsync<RpcException>(() =>
            new CreateProjectCommand { Id = Guid.CreateVersion7(), Name = " ", OrganizationId = graph.Organization.Id }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(WebAppFixture.Member)));
        badName.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        var badOrg = await Should.ThrowAsync<RpcException>(() =>
            new CreateProjectCommand { Id = Guid.CreateVersion7(), Name = "Valid", OrganizationId = Guid.NewGuid() }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(WebAppFixture.Member)));
        badOrg.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        // Remove with empty batch throws InvalidArgument.
        var emptyBatch = await Should.ThrowAsync<RpcException>(() =>
            new RemoveProjectCommand { Ids = [] }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(WebAppFixture.Member)));
        emptyBatch.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        // H-03: updating an invisible/missing project fails cleanly with Success == false.
        var outsiderResult = await new UpdateProjectCommand
        {
            Id = graph.Project.Id,
            Name = "Hijack",
            OrganizationId = graph.Organization.Id
        }.RemoteExecuteAsync(WebAppFixture.GrpcOptions(WebAppFixture.Outsider));
        outsiderResult.Success.ShouldBeFalse();

        // H-03: stale ExpectedVersion fails without mutating.
        var staleResult = await new UpdateProjectCommand
        {
            Id = graph.Project.Id,
            Name = "Stale gRPC",
            OrganizationId = graph.Organization.Id,
            ExpectedVersion = graph.Project.CreatedAt.AddSeconds(-10)
        }.RemoteExecuteAsync(WebAppFixture.GrpcOptions(WebAppFixture.Member));
        staleResult.Success.ShouldBeFalse();
        staleResult.Message.ShouldContain("changed");
    }

    [Fact]
    public async Task UserHandlers_EnforcePasswordPolicyAndUniqueLoginOverGrpc()
    {
        var login = $"grpc-user-{Guid.NewGuid():N}";
        var id = Guid.CreateVersion7();

        // Whitespace password fails Domain PasswordPolicy on create.
        var weakCreate = await Should.ThrowAsync<RpcException>(() =>
            new CreateUserCommand { Id = id, Name = "Weak", Login = login, Password = "   " }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(admin: true)));
        weakCreate.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        var created = await new CreateUserCommand { Id = id, Name = "Valid User", Login = login, Password = "Integration@123" }
            .RemoteExecuteAsync(WebAppFixture.GrpcOptions(admin: true));
        created.Success.ShouldBeTrue();

        // Duplicate login maps to AlreadyExists.
        var duplicate = await Should.ThrowAsync<RpcException>(() =>
            new CreateUserCommand { Id = Guid.CreateVersion7(), Name = "Dup", Login = login, Password = "Integration@123" }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(admin: true)));
        duplicate.StatusCode.ShouldBe(StatusCode.AlreadyExists);

        // M-11 Parity: whitespace password on update is rejected, whereas empty string keeps current password.
        var whitespaceUpdate = await Should.ThrowAsync<RpcException>(() =>
            new UpdateUserCommand { Id = id, Name = "Still Valid", Login = login, Password = "   " }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions(admin: true)));
        whitespaceUpdate.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        var keepPasswordUpdate = await new UpdateUserCommand { Id = id, Name = "Renamed Via Grpc", Login = login, Password = "" }
            .RemoteExecuteAsync(WebAppFixture.GrpcOptions(admin: true));
        keepPasswordUpdate.Success.ShouldBeTrue();

        await using var conn = app.CreateConnection();
        var storedHash = await conn.ExecuteScalarAsync<string>("""SELECT "Password" FROM "Users" WHERE "Id" = @id""", new { id });
        new Infrastructure.Common.Security.Argon2PasswordHasher().Verify("Integration@123", storedHash).ShouldBeTrue();
    }

    [Fact]
    public async Task ValidationInterceptor_MapsCancellationTimeoutAndSanitizesUnexpectedErrors()
    {
        var interceptor = new ValidationInterceptor(NullLogger<ValidationInterceptor>.Instance);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var cancelled = await Should.ThrowAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<object, object>(
                new object(),
                new StubServerCallContext(cts.Token),
                (_, context) => throw new OperationCanceledException(context.CancellationToken)));
        cancelled.StatusCode.ShouldBe(StatusCode.Cancelled);

        var timedOut = await Should.ThrowAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<object, object>(
                new object(),
                new StubServerCallContext(CancellationToken.None),
                (_, _) => throw new TimeoutException("socket wait elapsed")));
        timedOut.StatusCode.ShouldBe(StatusCode.DeadlineExceeded);

        var internalError = await Should.ThrowAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<object, object>(
                new object(),
                new StubServerCallContext(CancellationToken.None),
                (_, _) => throw new InvalidOperationException("sensitive internal SQL string")));
        internalError.StatusCode.ShouldBe(StatusCode.Internal);
        internalError.Status.Detail.ShouldBe("An unexpected error occurred.");
        internalError.Status.Detail.ShouldNotContain("sensitive");
    }

    private static async Task<RpcException?> CallListAsync(
        GrpcChannel channel, Method<byte[], byte[]> method, byte[] payload, CancellationToken cancellationToken)
    {
        try
        {
            var options = new CallOptions(headers: WebAppFixture.GrpcOptions().Headers, cancellationToken: cancellationToken);
            await channel.CreateCallInvoker().AsyncUnaryCall(method, null, options, payload);
            return null;
        }
        catch (RpcException ex)
        {
            return ex;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private sealed class StubServerCallContext(CancellationToken cancellationToken) : ServerCallContext
    {
        protected override string MethodCore => "/test.Service/Call";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "127.0.0.1";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => [];
        protected override CancellationToken CancellationTokenCore => cancellationToken;
        protected override Metadata ResponseTrailersCore => [];
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new(null, []);
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
            throw new NotSupportedException();
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }
}
