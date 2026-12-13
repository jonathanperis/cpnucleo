using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Security;

/// <summary>
/// Applies <see cref="IAccessGuard"/> to every EF Core write, checking both the original row (what
/// the caller is allowed to touch) and the new values (where the caller is moving it to).
/// </summary>
public sealed class AccessGuardInterceptor(IAccessGuard accessGuard) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context) await AuthorizeAsync(context, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        // Synchronous saves are only used by tooling; authorize with the same rules.
        if (eventData.Context is { } context) AuthorizeAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        return result;
    }

    private async Task AuthorizeAsync(DbContext context, CancellationToken cancellationToken)
    {
        var entries = context.ChangeTracker.Entries<BaseEntity>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();
        if (entries.Length == 0) return;

        var session = new DatabaseSession(context.Database.GetDbConnection(), context.Database.CurrentTransaction?.GetDbTransaction());
        var verified = new HashSet<(AccessTarget Target, AccessOperation Operation)>();

        async Task EnsureOnceAsync(AccessTarget target, AccessOperation operation)
        {
            if (verified.Add((target, operation)))
                await accessGuard.EnsureCanWriteAsync(target, operation, session, cancellationToken).ConfigureAwait(false);
        }

        foreach (var entry in entries)
        {
            var current = ResourceAccess.TargetOf(entry.Entity);
            if (entry.State == EntityState.Added)
            {
                await EnsureOnceAsync(current, AccessOperation.Create).ConfigureAwait(false);
                continue;
            }

            var original = ResourceAccess.TargetOf((BaseEntity)entry.OriginalValues.ToObject());
            await EnsureOnceAsync(original, AccessOperation.Modify).ConfigureAwait(false);
            if (current != original)
                await EnsureOnceAsync(current, AccessOperation.Reassign).ConfigureAwait(false);
        }
    }
}
