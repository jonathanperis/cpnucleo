namespace WebApi.Common.Models;

/// <summary>
/// Shared response model for the removal of entities.
/// </summary>
public class RemoveResponse : IWriteOutcome
{
    /// <summary>
    /// Gets or sets a value indicating whether the removal was successful.
    /// </summary>
    public bool Success { get; set; }
}
