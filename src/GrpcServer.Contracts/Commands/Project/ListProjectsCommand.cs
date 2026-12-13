namespace GrpcServer.Contracts.Commands.Project;

/// <summary>
/// Command model for listing projects.
/// </summary>
public class ListProjectsCommand : ICommand<ListProjectsResult>
{
    /// <summary>
    /// Gets or sets the pagination parameters for the request.
    /// </summary>
    public PaginationParams? Pagination { get; set; }
}

/// <summary>
/// Result model for the list of projects.
/// </summary>
public class ListProjectsResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the list was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets a message providing additional information about the result.
    /// </summary>
    public string Message { get; set; } = string.Empty;
    
    /// <summary>
    /// Gets or sets the paginated result of projects.
    /// </summary>
    public PaginatedResult<ProjectDto?> Result { get; set; } = new();
}
