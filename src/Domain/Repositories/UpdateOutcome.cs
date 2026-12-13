namespace Domain.Repositories;

/// <summary>
/// Outcome of an optimistic-concurrency conditional update.
/// </summary>
public enum UpdateOutcome
{
    Updated,
    NotFound,
    VersionConflict
}
