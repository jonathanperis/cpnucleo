namespace Application.Features.Projects.CreateProject;

public sealed record CreateProjectRequest(Guid Id, string? Name, Guid OrganizationId);

/// <summary>The outcome of creating a project; <paramref name="Project"/> is set on success.</summary>
/// <param name="Success">Whether the project was created.</param>
/// <param name="Message">A client-safe description of the outcome.</param>
/// <param name="Project">The created project, on success.</param>
/// <param name="IdInUse">The failure is a duplicate client-supplied Id (a conflict, not invalid input).</param>
public sealed record CreateProjectResult(bool Success, string Message, ProjectDetails? Project = null, bool IdInUse = false);

public interface IProjectCreateStore
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the project and, when <paramref name="creatorUserId"/> refers to an active user,
    /// makes that user a member in the same transaction.
    /// </summary>
    Task<Project> AddAsync(Project project, Guid? creatorUserId, CancellationToken cancellationToken = default);
}

public sealed class CreateProjectHandler(
    IProjectCreateStore store,
    ICurrentUser currentUser,
    ILogger<CreateProjectHandler> logger,
    IAccessGuard? accessGuard = null)
{
    public async Task<CreateProjectResult> ExecuteAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        logger.LogInformation("Service started processing request for project Id: {ProjectId}", request.Id);

        // Authorize before probing existence or inserting so unauthenticated callers cannot enumerate Ids.
        if (accessGuard is not null)
        {
            await accessGuard.EnsureCanWriteAsync(new AccessTarget(typeof(Project)), AccessOperation.Create, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        else if (!currentUser.HasFullAccess && currentUser.UserId is null)
        {
            throw new AccessDeniedException("Authentication is required.");
        }

        // Domain factory enforces Name and OrganizationId invariants identically across REST and gRPC.
        var newItem = Project.Create(request.Name, request.OrganizationId, request.Id);

        if (request.Id != Guid.Empty)
        {
            logger.LogInformation("Checking if a project entity exists with Id: {ProjectId}", request.Id);
            var itemExists = await store.ExistsAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (itemExists)
            {
                logger.LogWarning("Project Id conflict for Id: {ProjectId}", request.Id);
                return new CreateProjectResult(false, "this Id is already in use!", IdInUse: true);
            }
        }

        logger.LogInformation("Created new project entity with Id: {ProjectId}", newItem.Id);

        logger.LogInformation("Adding project to store.");
        var creator = currentUser.IsSystem ? null : currentUser.UserId;
        var createdItem = await store.AddAsync(newItem, creator, cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Service completed successfully.");
        return new CreateProjectResult(true, "Project created successfully.", ProjectDetails.FromEntity(createdItem));
    }
}
