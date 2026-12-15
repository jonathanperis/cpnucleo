using WebApi.Common.Extensions;

namespace WebApi.Unit.Tests.Common.Extensions;

public class ListingSseExtensionsTests
{
    [TestCase("text/event-stream", true)]
    [TestCase("application/json, text/event-stream;q=0.5", true)]
    [TestCase("TEXT/EVENT-STREAM", true)]
    [TestCase("text/event-stream;q=0", false)]
    [TestCase("application/json", false)]
    [TestCase("not a media type", false)]
    [TestCase("", false)]
    public void AcceptsServerSentEvents_HonorsMediaTypeAndQuality(string accept, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = accept;

        context.Request.AcceptsServerSentEvents().ShouldBe(expected);
    }

    [Test]
    public async Task ListingStream_StopsQuietlyWhenTheClientDisconnects()
    {
        using var cancellation = new CancellationTokenSource();
        var notifier = new ListingChangeNotifier();
        var snapshots = 0;
        var stream = ListingSseExtensions.CreateListingStream("Project", _ => Task.FromResult(++snapshots), notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance, cancellation.Token);

        await using var enumerator = stream.GetAsyncEnumerator(cancellation.Token);
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.ShouldBe(1);

        notifier.NotifyChanged("Project");
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.ShouldBe(2);

        await cancellation.CancelAsync();
        (await enumerator.MoveNextAsync()).ShouldBeFalse();
    }

    [Test]
    public async Task ListingStream_SkipsDuplicateEvents_WhenSnapshotIsUnchangedOnNotification()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var notifier = new ListingChangeNotifier();
        var projectId = Guid.CreateVersion7();
        var orgId = Guid.CreateVersion7();
        var createdAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var currentName = "Initial";
        var snapshotCalls = 0;

        Task<WebApi.Endpoints.Project.ListProjects.Response> GetSnapshot(CancellationToken _)
        {
            Interlocked.Increment(ref snapshotCalls);
            // Return a fresh Response and List instance each time to confirm structural/JSON diffing.
            return Task.FromResult(new WebApi.Endpoints.Project.ListProjects.Response
            {
                Result = new PaginatedResult<WebApi.Common.Dtos.ProjectDto?>
                {
                    Data =
                    [
                        new WebApi.Common.Dtos.ProjectDto
                        {
                            Id = projectId,
                            CreatedAt = createdAt,
                            Name = currentName,
                            OrganizationId = orgId
                        }
                    ],
                    TotalCount = 1,
                    PageNumber = 1,
                    PageSize = 10
                }
            });
        }

        var stream = ListingSseExtensions.CreateListingStream("Project", GetSnapshot, notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance, cancellation.Token);

        await using var enumerator = stream.GetAsyncEnumerator(cancellation.Token);
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.Result.Data!.Single()!.Name.ShouldBe("Initial");

        var nextMove = enumerator.MoveNextAsync().AsTask();

        // Notify twice without changing the underlying snapshot — neither wake should yield a duplicate event.
        notifier.NotifyChanged("Project");
        await WaitUntilAsync(() => Volatile.Read(ref snapshotCalls) >= 2, cancellation.Token);
        notifier.NotifyChanged("Project");
        await WaitUntilAsync(() => Volatile.Read(ref snapshotCalls) >= 3, cancellation.Token);

        nextMove.IsCompleted.ShouldBeFalse("unchanged wakes must not emit duplicate SSE events");

        // Now change the snapshot and notify: the next event must arrive immediately.
        currentName = "Renamed";
        notifier.NotifyChanged("Project");

        (await nextMove).ShouldBeTrue();
        enumerator.Current.Result.Data!.Single()!.Name.ShouldBe("Renamed");

        await cancellation.CancelAsync();
        (await enumerator.MoveNextAsync()).ShouldBeFalse();
    }

    [Test]
    public async Task ListingStream_EmitsHeartbeatWithoutDuplicateEvent_WhenPeriodicRefreshIsUnchanged()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var notifier = new ListingChangeNotifier();
        var value = "same";
        var heartbeats = 0;

        var stream = ListingSseExtensions.CreateListingStream(
            "Project",
            _ => Task.FromResult(new { Value = Volatile.Read(ref value) }),
            notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
            cancellation.Token,
            onHeartbeat: _ =>
            {
                Interlocked.Increment(ref heartbeats);
                return Task.CompletedTask;
            },
            refreshInterval: TimeSpan.FromMilliseconds(25));

        await using var enumerator = stream.GetAsyncEnumerator(cancellation.Token);
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.Value.ShouldBe("same");

        var nextMove = enumerator.MoveNextAsync().AsTask();
        await WaitUntilAsync(() => Volatile.Read(ref heartbeats) >= 2, cancellation.Token);
        nextMove.IsCompleted.ShouldBeFalse("unchanged periodic refreshes must emit heartbeats instead of duplicate snapshots");

        // External write without NotifyChanged converges on the next periodic refresh.
        Volatile.Write(ref value, "external-update");
        (await nextMove).ShouldBeTrue();
        enumerator.Current.Value.ShouldBe("external-update");

        await cancellation.CancelAsync();
        (await enumerator.MoveNextAsync()).ShouldBeFalse();
    }

    [Test]
    public async Task ListingStream_EmitsHeartbeatWithoutDuplicateEvent_WhenFrequentNotificationsKeepSnapshotUnchanged()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var notifier = new ListingChangeNotifier();
        var value = "same";
        var snapshotCalls = 0;
        var heartbeats = 0;

        var stream = ListingSseExtensions.CreateListingStream(
            "Project",
            _ =>
            {
                Interlocked.Increment(ref snapshotCalls);
                return Task.FromResult(new { Value = Volatile.Read(ref value) });
            },
            notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
            cancellation.Token,
            onHeartbeat: _ =>
            {
                Interlocked.Increment(ref heartbeats);
                return Task.CompletedTask;
            },
            refreshInterval: TimeSpan.FromMilliseconds(100));

        await using var enumerator = stream.GetAsyncEnumerator(cancellation.Token);
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.Value.ShouldBe("same");

        var nextMove = enumerator.MoveNextAsync().AsTask();

        // Notify well below refreshInterval so WaitForChangeAsync never times out while total silence exceeds refreshInterval.
        while (Volatile.Read(ref heartbeats) < 2)
        {
            cancellation.Token.ThrowIfCancellationRequested();
            var beforeCalls = Volatile.Read(ref snapshotCalls);
            notifier.NotifyChanged("Project");
            await WaitUntilAsync(() => Volatile.Read(ref snapshotCalls) > beforeCalls, cancellation.Token);
            await Task.Delay(10, cancellation.Token);
        }

        Volatile.Read(ref snapshotCalls).ShouldBeGreaterThanOrEqualTo(4);
        nextMove.IsCompleted.ShouldBeFalse("frequent unchanged notifications must keep heartbeats alive without emitting duplicate events");

        Volatile.Write(ref value, "updated");
        notifier.NotifyChanged("Project");
        (await nextMove).ShouldBeTrue();
        enumerator.Current.Value.ShouldBe("updated");

        await cancellation.CancelAsync();
        (await enumerator.MoveNextAsync()).ShouldBeFalse();
    }

    [Test]
    public async Task ListingStream_ClosesWhenSessionBecomesInvalid_EvenIfSnapshotIsUnchanged()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var notifier = new ListingChangeNotifier();
        var valid = true;

        var stream = ListingSseExtensions.CreateListingStream(
            "Project",
            _ => Task.FromResult("unchanged"),
            notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
            cancellation.Token,
            sessionIsValid: _ => Task.FromResult(Volatile.Read(ref valid)),
            refreshInterval: TimeSpan.FromMilliseconds(25));

        await using var enumerator = stream.GetAsyncEnumerator(cancellation.Token);
        (await enumerator.MoveNextAsync()).ShouldBeTrue();
        enumerator.Current.ShouldBe("unchanged");

        Volatile.Write(ref valid, false);
        (await enumerator.MoveNextAsync()).ShouldBeFalse();
    }

    [Test]
    public async Task SendEventStreamAsync_InterleavesKeepaliveCleanlyWithoutDuplicateDataFrames()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var notifier = new ListingChangeNotifier();
        var value = "first";
        var heartbeats = 0;
        var snapshotsEmitted = 0;

        var services = new ServiceCollection();
        services.AddSingleton(A.Fake<Microsoft.Extensions.Hosting.IHostApplicationLifetime>());
        var context = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };
        using var body = new MemoryStream();
        context.Response.Body = body;

        var stream = ListingSseExtensions.CreateListingStream(
            "Project",
            _ =>
            {
                var current = Volatile.Read(ref value);
                if (current == "second") Interlocked.Increment(ref snapshotsEmitted);
                return Task.FromResult(new { Value = current });
            },
            notifier,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
            cancellation.Token,
            onHeartbeat: async token =>
            {
                await context.Response.WriteAsync(": keepalive\n\n", token);
                await context.Response.Body.FlushAsync(token);
                Interlocked.Increment(ref heartbeats);
            },
            refreshInterval: TimeSpan.FromMilliseconds(25));

        var streamingTask = context.Response.SendEventStreamAsync("listing", stream, cancellation.Token);

        await WaitUntilAsync(() => Volatile.Read(ref heartbeats) >= 2, cancellation.Token);
        Volatile.Write(ref value, "second");
        notifier.NotifyChanged("Project");
        await WaitUntilAsync(() => Volatile.Read(ref snapshotsEmitted) >= 1, cancellation.Token);
        await Task.Delay(50, cancellation.Token);
        await cancellation.CancelAsync();
        await streamingTask;

        var wire = System.Text.Encoding.UTF8.GetString(body.ToArray());
        var dataLines = wire.Split('\n').Where(line => line.StartsWith("data:", StringComparison.Ordinal)).ToArray();

        wire.ShouldContain(": keepalive\n\n");
        wire.ShouldContain("event: listing");
        dataLines.Length.ShouldBe(2, $"expected exactly initial + changed data frames, got:\n{wire}");
        dataLines[0].ShouldContain("\"first\"");
        dataLines[1].ShouldContain("\"second\"");
    }

    private static async Task WaitUntilAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        while (!condition())
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(10, cancellationToken);
        }
    }
}
