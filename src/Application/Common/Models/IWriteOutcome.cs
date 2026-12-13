namespace Application.Common.Models;

/// <summary>
/// Marker for write response DTOs whose <see cref="Success"/> flag gates post-processing notifications.
/// </summary>
public interface IWriteOutcome
{
    bool Success { get; }
}
