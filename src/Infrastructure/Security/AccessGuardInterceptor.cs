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
        HashSet<AccessTarget>? creates = null;
        HashSet<AccessTarget>? modifies = null;
        HashSet<AccessTarget>? reassigns = null;

        foreach (var entry in entries)
        {
            var current = ResourceAccess.TargetOf(entry.Entity);
            if (entry.State == EntityState.Added)
            {
                (creates ??= []).Add(current);
                continue;
            }

            var original = ResourceAccess.TargetOf((BaseEntity)entry.OriginalValues.ToObject());
            (modifies ??= []).Add(original);
            if (current != original)
                (reassigns ??= []).Add(current);
        }

        // Check existing-row visibility (Modify -> 404) before destination checks (Reassign/Create -> 403).
        if (modifies is { Count: > 0 })
            await accessGuard.EnsureCanWriteManyAsync(modifies, AccessOperation.Modify, session, cancellationToken).ConfigureAwait(false);
        if (reassigns is { Count: > 0 })
            await accessGuard.EnsureCanWriteManyAsync(reassigns, AccessOperation.Reassign, session, cancellationToken).ConfigureAwait(false);
        if (creates is { Count: > 0 })
            await accessGuard.EnsureCanWriteManyAsync(creates, AccessOperation.Create, session, cancellationToken).ConfigureAwait(false);
    }
}
