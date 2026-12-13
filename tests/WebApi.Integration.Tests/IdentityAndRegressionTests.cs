using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Common.Security;
using Dapper;
using Domain.Common.Security;
using Domain.Entities;
using Grpc.Core;
using GrpcServer.Contracts.Commands.Workflow;
using IdentityApi.Oidc;
using Infrastructure.Common.Context;
using Infrastructure.Common.Security;
using Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace WebApi.Integration.Tests;

/// <summary>
/// High-risk IdentityApi race/security tests (H-01 concurrent replay, L-12 logoutId,
/// signing key rotation, login concurrency & input bounds) and Wave B1/B2 behavioral
/// regressions across REST, gRPC, EF Core and SSE.
/// </summary>
[Collection("Database")]
public class IdentityAndRegressionTests(WebAppFixture app)
{
    private const string Password = "Integration@123";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RefreshToken_ConcurrentReplayRace_AllowsOnlyOneAndEndsSession()
    {
        var (userId, login) = await CreateUserAsync();
        using var browser = app.CreateIdentityClient();
        var initial = await OidcBrowser.SignInAsync(browser, login, Password);

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = Enumerable.Range(0, 6).Select(async _ =>
        {
            await gate.Task;
            return await OidcBrowser.RefreshAsync(browser, initial.RefreshToken);
        }).ToArray();

        gate.SetResult();
        var responses = await Task.WhenAll(attempts);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        var losers = responses.Where(r => r.StatusCode != HttpStatusCode.OK).ToArray();
        losers.Length.ShouldBe(5);
        foreach (var loser in losers)
        {
            loser.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await OidcBrowser.ErrorAsync(loser)).ShouldBe("invalid_grant");
        }

        // The winner's newly issued refresh token is unusable because the replay ended the session.
        var winner = await OidcBrowser.ReadTokensAsync(responses.Single(r => r.StatusCode == HttpStatusCode.OK));
        (await OidcBrowser.ErrorAsync(await OidcBrowser.RefreshAsync(browser, winner.RefreshToken))).ShouldBe("invalid_grant");

        await using var conn = app.CreateConnection();
        (await conn.ExecuteScalarAsync<int>(
            """SELECT count(*) FROM "IdentitySessions" WHERE "UserId" = @userId AND "EndedAt" IS NOT NULL""",
            new { userId })).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task PersistedGrantStore_UpsertWithNullConsumedTime_PreservesConsumedTimestampAndRejectsReplay()
    {
        var (userId, login) = await CreateUserAsync();
        using var browser = app.CreateIdentityClient();
        var tokens = await OidcBrowser.SignInAsync(browser, login, Password);

        await using var dataSource = NpgsqlDataSource.Create(app.ConnectionString);
        var store = new PersistedGrantStore(dataSource);
        await using var conn = app.CreateConnection();
        var stored = await conn.QuerySingleAsync<Open.IdentityServer.Models.PersistedGrant>("""
            SELECT g."Key", g."Type", g."SubjectId", g."SessionId", g."ClientId", g."Description",
                   g."CreationTime", g."Expiration", g."ConsumedTime", g."Data"
            FROM "IdentityPersistedGrants" g
            JOIN "IdentitySessions" s ON s."Id" = g."SessionId"
            WHERE s."UserId" = @userId AND g."Type" = 'refresh_token'
            ORDER BY g."CreationTime" DESC
            LIMIT 1
            """, new { userId });

        var consumedAt = new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);
        (await store.TryConsumeAsync(stored.Key, consumedAt, Cancellation)).ShouldBeTrue();

        // A subsequent StoreAsync/UpsertAsync carrying ConsumedTime = null must not clear ConsumedTime.
        await store.StoreAsync(new Open.IdentityServer.Models.PersistedGrant
        {
            Key = stored.Key,
            Type = stored.Type,
            SubjectId = stored.SubjectId,
            SessionId = stored.SessionId,
            ClientId = stored.ClientId,
            Description = stored.Description,
            CreationTime = stored.CreationTime,
            Expiration = stored.Expiration,
            ConsumedTime = null,
            Data = stored.Data
        });

        var reloaded = await store.GetAsync(stored.Key);
        reloaded.ShouldNotBeNull();
        reloaded.ConsumedTime.ShouldNotBeNull();

        // Replaying the refresh token must still be rejected and end the session.
        var replay = await OidcBrowser.RefreshAsync(browser, tokens.RefreshToken);
        replay.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OidcBrowser.ErrorAsync(replay)).ShouldBe("invalid_grant");
        (await conn.ExecuteScalarAsync<DateTime?>(
            """SELECT "EndedAt" FROM "IdentitySessions" WHERE "Id" = @sessionId""",
            new { sessionId = stored.SessionId })).ShouldNotBeNull();
    }

    [Fact]
    public async Task AuthorizationCode_ConcurrentReplayRace_AllowsOnlyOneAndEndsSession()
    {
        var (userId, login) = await CreateUserAsync();
        using var browser = app.CreateIdentityClient();
        var pkce = OidcBrowser.Pkce.Create();
        var signInPage = await OidcBrowser.AuthorizeAsync(browser, pkce);
        var signedIn = await OidcBrowser.PostSignInAsync(browser, login, Password, OidcBrowser.Query(signInPage, "authRequest"));
        var callback = await OidcBrowser.FollowToCallbackAsync(browser, signedIn.Headers.Location!);
        var code = OidcBrowser.Query(callback, "code");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = Enumerable.Range(0, 6).Select(async _ =>
        {
            await gate.Task;
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = OidcBrowser.ClientId,
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = OidcBrowser.RedirectUri,
                ["code_verifier"] = pkce.Verifier
            });
            return await browser.PostAsync("/connect/token", form, Cancellation);
        }).ToArray();

        gate.SetResult();
        var responses = await Task.WhenAll(attempts);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        foreach (var loser in responses.Where(r => r.StatusCode != HttpStatusCode.OK))
        {
            loser.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await OidcBrowser.ErrorAsync(loser)).ShouldBe("invalid_grant");
        }

        // Wait briefly for loser session revocation if still committing asynchronously, then verify EndedAt.
        await using var conn = app.CreateConnection();
        (await conn.ExecuteScalarAsync<int>(
            """SELECT count(*) FROM "IdentitySessions" WHERE "UserId" = @userId AND "EndedAt" IS NOT NULL""",
            new { userId })).ShouldBeGreaterThan(0);

        var winner = await OidcBrowser.ReadTokensAsync(responses.Single(r => r.StatusCode == HttpStatusCode.OK));
        (await OidcBrowser.ErrorAsync(await OidcBrowser.RefreshAsync(browser, winner.RefreshToken))).ShouldBe("invalid_grant");
    }

    [Fact]
    public async Task LogoutWithoutValidLogoutId_RedirectsSafelyWithoutEndingActiveSession()
    {
        var (userId, login) = await CreateUserAsync();
        using var browser = app.CreateIdentityClient();
        var tokens = await OidcBrowser.SignInAsync(browser, login, Password);

        foreach (var path in new[] { "/api/account/logout", "/api/account/logout?logoutId=forged-logout-id" })
        {
            var response = await browser.GetAsync(path, Cancellation);
            response.StatusCode.ShouldBe(HttpStatusCode.Found);
            response.Headers.Location!.GetLeftPart(UriPartial.Path).ShouldBe($"{WebAppFixture.WebOrigin}/login/");
        }

        await using var conn = app.CreateConnection();
        (await conn.ExecuteScalarAsync<DateTime?>(
            """SELECT "EndedAt" FROM "IdentitySessions" WHERE "UserId" = @userId""",
            new { userId })).ShouldBeNull("missing or forged logoutId must not end the session (L-12)");

        (await OidcBrowser.RefreshAsync(browser, tokens.RefreshToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AccountErrorAndOversizedLoginBounds_ReturnExpectedResponsesWithoutLockingUser()
    {
        var (_, login) = await CreateUserAsync();
        using var browser = app.CreateIdentityClient();

        // Unknown / missing errorId returns 404 JSON envelope.
        var missingError = await browser.GetAsync("/api/account/error?errorId=does-not-exist", Cancellation);
        missingError.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await missingError.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("statusCode").GetInt32().ShouldBe(404);

        var authRequest = OidcBrowser.Query(await OidcBrowser.AuthorizeAsync(browser, OidcBrowser.Pkce.Create()), "authRequest");

        // Oversized login and password are rejected before Argon2id work and without tripping lockout.
        for (var i = 0; i < IdentityApi.Security.LoginThrottle.MaximumFailures + 2; i++)
        {
            var oversizedLogin = await OidcBrowser.PostSignInAsync(browser, new string('a', Domain.Common.Guard.LoginMaxLength + 1), Password, authRequest);
            OidcBrowser.Query(oversizedLogin.Headers.Location!, "error").ShouldBe("invalid");

            var oversizedPassword = await OidcBrowser.PostSignInAsync(browser, login, new string('x', PasswordPolicy.MaximumLength + 1), authRequest);
            OidcBrowser.Query(oversizedPassword.Headers.Location!, "error").ShouldBe("invalid");
        }

        var valid = await OidcBrowser.PostSignInAsync(browser, login, Password, authRequest);
        valid.StatusCode.ShouldBe(HttpStatusCode.Found);
        valid.Headers.Location!.OriginalString.ShouldStartWith("/connect/authorize/callback?", Case.Sensitive);
        var callback = await OidcBrowser.FollowToCallbackAsync(browser, valid.Headers.Location!);
        OidcBrowser.Query(callback, "code").ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task LoginConcurrencyCap_RejectsOrCompletesCleanlyUnderBurst()
    {
        var (_, login) = await CreateUserAsync();
        await using var identity = app.CreateIdentityFactory(disableRateLimiting: true);
        using var setupBrowser = WebAppFixture.CreateBrowserClient(identity);
        var authRequest = OidcBrowser.Query(await OidcBrowser.AuthorizeAsync(setupBrowser, OidcBrowser.Pkce.Create()), "authRequest");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = Enumerable.Range(0, 22).Select(async i =>
        {
            using var client = WebAppFixture.CreateBrowserClient(identity);
            await gate.Task;
            return await OidcBrowser.PostSignInAsync(client, $"burst-{i}-{login}", "Wrong@12345", authRequest);
        }).ToArray();

        gate.SetResult();
        var responses = await Task.WhenAll(attempts);

        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.Found || r.StatusCode == HttpStatusCode.TooManyRequests);
        foreach (var limited in responses.Where(r => r.StatusCode == HttpStatusCode.TooManyRequests))
        {
            (await limited.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("statusCode").GetInt32().ShouldBe(429);
        }
    }

    [Fact]
    public async Task SigningKeyRing_PrePublishesSuccessorKeyInsidePublishAheadWindow()
    {
        var oldKeyId = $"expiring-{Guid.NewGuid():N}";
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Identity:KeyEncryptionSecret"] = WebAppFixture.KeyEncryptionSecret
            })
            .Build();
        var protector = new IdentityKeyProtector(configuration);
        var protectedKey = protector.Protect(rsa.ExportPkcs8PrivateKey(), "signing-key");
        var now = DateTime.UtcNow;

        await using (var conn = app.CreateConnection())
        {
            await conn.ExecuteAsync("""
                INSERT INTO "IdentitySigningKeys" ("Id", "Algorithm", "ProtectedKey", "CreatedAt", "ActivatesAt", "RetiresAt")
                VALUES (@Id, 'RS256', @ProtectedKey, @CreatedAt, @ActivatesAt, @RetiresAt)
                """, new
            {
                Id = oldKeyId,
                ProtectedKey = protectedKey,
                CreatedAt = now - TimeSpan.FromDays(90),
                ActivatesAt = now - IdentityApi.Oidc.SigningKeyRing.RotationPeriod + TimeSpan.FromHours(6),
                RetiresAt = now + TimeSpan.FromDays(8)
            });
        }

        try
        {
            var (api, identity) = app.CreateHosts(new Dictionary<string, string?> { ["Jwt:SigningPrivateKey"] = "" });
            await using (api)
            await using (identity)
            {
                using var client = identity.CreateClient();
                var jwks = await client.GetFromJsonAsync<JsonElement>("/.well-known/openid-configuration/jwks", Cancellation);
                var kids = jwks.GetProperty("keys").EnumerateArray().Select(k => k.GetProperty("kid").GetString()).ToList();

                kids.ShouldContain(oldKeyId);
                kids.Count.ShouldBeGreaterThanOrEqualTo(2, "a successor key must be pre-published alongside the rotating key");
            }
        }
        finally
        {
            await using var cleanup = app.CreateConnection();
            await cleanup.ExecuteAsync("""DELETE FROM "IdentitySigningKeys" WHERE "Id" = @oldKeyId""", new { oldKeyId });
        }
    }

    [Fact]
    public async Task RestCreateAndConcurrency_VerifyH02AndH05Regressions()
    {
        // H-05: Organization creation accepts omitted/null and empty Description.
        var nullOrgId = Guid.CreateVersion7();
        string? nullDescription = null;
        (await app.Client.PostAsJsonAsync("/api/organization", new { id = nullOrgId, name = "Null Desc Org", description = nullDescription }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await app.Client.PostAsJsonAsync("/api/organization", new { id = Guid.CreateVersion7(), name = "Empty Desc Org", description = "" }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        // H-02: Updating or removing an EF-managed row removed concurrently returns 404 instead of 500.
        var graph = await app.CreateGraphAsync();
        var appointmentId = Guid.CreateVersion7();
        (await app.Client.PostAsJsonAsync("/api/appointment", new
        {
            id = appointmentId,
            description = "Target",
            keepDate = DateTime.UtcNow,
            amountHours = 1,
            assignmentId = graph.Assignment.Id,
            userId = graph.User.Id
        }, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using (var remove = new HttpRequestMessage(HttpMethod.Delete, "/api/appointment")
        {
            Content = JsonContent.Create(new { ids = new[] { appointmentId } })
        })
        {
            (await app.Client.SendAsync(remove, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await app.Client.PatchAsJsonAsync("/api/appointment", new
        {
            id = appointmentId,
            description = "Late edit",
            keepDate = DateTime.UtcNow,
            amountHours = 2,
            assignmentId = graph.Assignment.Id,
            userId = graph.User.Id
        }, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Also exercise DbUpdateConcurrencyException handling in ApiExceptionMiddleware directly.
        var middleware = new Infrastructure.Http.ApiExceptionMiddleware(
            _ => throw new DbUpdateConcurrencyException("simulated concurrent row deletion"),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Infrastructure.Http.ApiExceptionMiddleware>.Instance);
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(httpContext);
        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task AppointmentRestore_WithSoftDeletedParent_AuthorizesBeforeRelationshipTriggers()
    {
        var secondMember = TestAccount.Create("co-member");
        await using (var conn = app.CreateConnection())
        {
            await conn.ExecuteAsync("""
                INSERT INTO "Users" ("Id", "Name", "Login", "Password", "Salt", "CreatedAt", "Active")
                VALUES (@Id, 'Co-Member', @Login, @PasswordHash, '', now(), true)
                """, secondMember);
        }

        var graph = await app.CreateGraphAsync(WebAppFixture.Member, secondMember);
        var appointment = Domain.Entities.Appointment.Create("Tracked", DateTime.UtcNow, 1, graph.Assignment.Id, WebAppFixture.Member.Id);
        await using (var db = app.CreateDbContext())
        {
            db.Add(appointment);
            await db.SaveChangesAsync(Cancellation);
        }

        // Remove the appointment, then soft-delete its parent assignment.
        using (var rmAppt = new HttpRequestMessage(HttpMethod.Delete, "/api/appointment") { Content = JsonContent.Create(new { ids = new[] { appointment.Id } }) })
            (await app.Client.SendAsync(rmAppt, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using (var rmAssign = new HttpRequestMessage(HttpMethod.Delete, "/api/assignment") { Content = JsonContent.Create(new { ids = new[] { graph.Assignment.Id } }) })
            (await app.Client.SendAsync(rmAssign, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // M-03: Project co-member (not the owner of this appointment) hits AccessDenied -> 403, not 400 from the FK trigger.
        using var coMemberClient = app.CreateClient(secondMember);
        (await coMemberClient.PostAsJsonAsync("/api/appointment/restore", new { ids = new[] { appointment.Id } }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // M-03: Outsider hits RecordNotFound -> 404, not 400 from the FK trigger.
        using var outsiderClient = app.CreateClient(WebAppFixture.Outsider);
        (await outsiderClient.PostAsJsonAsync("/api/appointment/restore", new { ids = new[] { appointment.Id } }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Owner IS authorized, so the DB relationship integrity trigger answers 400.
        using var ownerClient = app.CreateClient(WebAppFixture.Member);
        (await ownerClient.PostAsJsonAsync("/api/appointment/restore", new { ids = new[] { appointment.Id } }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData(",")]
    public async Task MalformedPaginationIds_AreRejectedOnBothTransports(string ids)
    {
        var rest = await app.Client.GetAsync($"/api/workflows?ids={Uri.EscapeDataString(ids)}", Cancellation);
        rest.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await rest.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("errors").TryGetProperty("ids", out _).ShouldBeTrue();

        var grpc = await Should.ThrowAsync<RpcException>(() =>
            new ListWorkflowsCommand { Pagination = new PaginationParams { Ids = ids } }
                .RemoteExecuteAsync(WebAppFixture.GrpcOptions()));
        grpc.StatusCode.ShouldBe(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task ZeroSessionCacheWindow_ImmediatelyRejectsOldTokensAfterPasswordChange()
    {
        const string newPassword = "ZeroCache@1234";
        var (_, login) = await CreateUserAsync();
        var (api, identity) = app.CreateHosts(new Dictionary<string, string?>
        {
            ["Auth:SessionValidationCacheSeconds"] = "0"
        });
        await using (api)
        await using (identity)
        {
            using var browser = WebAppFixture.CreateBrowserClient(identity);
            var tokens = await OidcBrowser.SignInAsync(browser, login, Password);

            using var apiClient = api.CreateClient();
            apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
            (await apiClient.GetAsync("/api/me", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

            // Change password via /api/me/password and verify the previous token fails immediately with 0 delay.
            (await apiClient.PostAsJsonAsync("/api/me/password",
                new { currentPassword = Password, newPassword }, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

            (await apiClient.GetAsync("/api/me", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            (await apiClient.GetAsync("/api/organizations?pageSize=1", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task Sse_WithExpiredTokenReturns401_AndUserProjectChangeNotifiesDependentProjectStream()
    {
        // M-09: Already expired JWT fails SSE immediately with 401.
        using (var expiredReq = new HttpRequestMessage(HttpMethod.Get, "/api/projects?pageSize=1"))
        {
            expiredReq.Headers.Accept.ParseAdd("text/event-stream");
            expiredReq.Headers.Authorization = new("Bearer", WebAppFixture.CreateToken(WebAppFixture.Admin, expiresAt: DateTime.UtcNow.AddSeconds(-30)));
            var expiredResp = await app.Client.SendAsync(expiredReq, HttpCompletionOption.ResponseHeadersRead, Cancellation);
            expiredResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        // M-10: Creating a UserProject membership notifies the member's Project SSE stream immediately (without waiting 15s).
        var membershipUser = TestAccount.Create("sse-member");
        await using (var conn = app.CreateConnection())
        {
            await conn.ExecuteAsync("""
                INSERT INTO "Users" ("Id", "Name", "Login", "Password", "Salt", "CreatedAt", "Active")
                VALUES (@Id, 'SSE Member', @Login, @PasswordHash, '', now(), true)
                """, membershipUser);
        }

        var graph = await app.CreateGraphAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        using var memberClient = app.CreateClient(membershipUser);
        using var sseRequest = new HttpRequestMessage(HttpMethod.Get, "/api/projects?pageSize=25");
        sseRequest.Headers.Accept.ParseAdd("text/event-stream");
        using var sseResponse = await memberClient.SendAsync(sseRequest, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        sseResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var reader = new StreamReader(await sseResponse.Content.ReadAsStreamAsync(timeout.Token));
        async Task<string> ReadNextDataAsync()
        {
            while (await reader.ReadLineAsync(timeout.Token) is { } line)
            {
                if (line.StartsWith("data:", StringComparison.Ordinal))
                    return line;
            }
            throw new InvalidOperationException("SSE stream ended before next event.");
        }

        var initial = await ReadNextDataAsync();
        initial.ShouldNotContain(graph.Project.Name!);

        // Grant membership via /api/userProject: PostProcessor notifies Project stream within 5s timeout.
        (await app.Client.PostAsJsonAsync("/api/userProject",
            new { id = Guid.CreateVersion7(), userId = membershipUser.Id, projectId = graph.Project.Id }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        var updated = await ReadNextDataAsync();
        updated.ShouldContain(graph.Project.Name!);
    }

    [Fact]
    public async Task PassphraseWithSpaces_WorksEndToEnd_AndEfQueryFiltersIsolateOutsiders()
    {
        const string passphrase = "Correct Horse! 99";
        var login = $"phrase-{Guid.NewGuid():N}@integration.test";
        var userId = Guid.CreateVersion7();

        (await app.Client.PostAsJsonAsync("/api/user",
            new { id = userId, name = "Passphrase User", login, password = passphrase }, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        using var browser = app.CreateIdentityClient();
        var tokens = await OidcBrowser.SignInAsync(browser, login, passphrase);
        tokens.AccessToken.ShouldNotBeNullOrWhiteSpace();

        // O-05: ApplicationDbContext constructed for an outsider isolates member-only projects and assignments.
        var memberGraph = await app.CreateGraphAsync(WebAppFixture.Member);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DB_CONNECTION_STRING"] = app.ConnectionString })
            .Build();
        await using var dataSource = NpgsqlDataSource.Create(app.ConnectionString);
        var outsiderUser = StaticCurrentUser.Member(WebAppFixture.Outsider.Id);
        var interceptor = new AccessGuardInterceptor(new AccessGuard(outsiderUser, dataSource));
        await using var outsiderDb = new ApplicationDbContext(configuration, interceptor, outsiderUser);

        (await outsiderDb.Projects!.AnyAsync(p => p.Id == memberGraph.Project.Id, Cancellation)).ShouldBeFalse();
        (await outsiderDb.Assignments!.AnyAsync(a => a.Id == memberGraph.Assignment.Id, Cancellation)).ShouldBeFalse();
    }

    private async Task<(Guid Id, string Login)> CreateUserAsync()
    {
        var id = Guid.CreateVersion7();
        var login = $"reg-{Guid.NewGuid():N}@integration.test";
        await using var connection = app.CreateConnection();
        await connection.ExecuteAsync("""
            INSERT INTO "Users" ("Id", "Name", "Login", "Password", "Salt", "CreatedAt", "Active")
            VALUES (@id, 'Regression', @login, @hash, '', now(), true)
            """, new { id, login, hash = new Argon2PasswordHasher().Hash(Password).Hash });
        return (id, login);
    }
}
