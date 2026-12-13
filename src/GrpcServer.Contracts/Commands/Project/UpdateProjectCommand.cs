namespace GrpcServer.Contracts.Commands.Project;

/// <summary>
/// Command model for updating a project.
/// </summary>
public class UpdateProjectCommand : ICommand<UpdateProjectResult>
{
    /// <summary>
    /// Gets or sets the unique identifier for the project.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the project.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the unique identifier for the organization.
    /// </summary>
    public Guid OrganizationId { get; set; }
    public DateTime? ExpectedVersion { get; set; }
}

/// <summary>
/// Result model for the updated project.
/// </summary>
public class UpdateProjectResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the update was successful.
    /// </summary>
    public bool Success { get; set; }
    
    /// <summary>
    /// Gets or sets a message providing additional information about the result.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}
