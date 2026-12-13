namespace WebApi.Endpoints.Project.CreateProject;

public class Endpoint(CreateProjectHandler handler) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/project");
        Group<ProjectGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Project), nameof(Domain.Entities.UserProject)));

        Summary(s =>
        {
            s.Summary = "Create a new project";
            s.Description = "Creates a new project record with the given data and custom Id. Validates uniqueness and returns the created project's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var result = await handler.ExecuteAsync(
            new CreateProjectRequest(request.Id, request.Name, request.OrganizationId),
            cancellationToken);

        if (!result.Success)
        {
            if (result.IdInUse)
                ThrowError(r => r.Id, result.Message, StatusCodes.Status409Conflict);

            ThrowError(result.Message, StatusCodes.Status400BadRequest);
        }

        Response.Project = result.Project is null
            ? null
            : new ProjectDto
            {
                Id = result.Project.Id,
                CreatedAt = result.Project.CreatedAt,
                Name = result.Project.Name,
                OrganizationId = result.Project.OrganizationId
            };

        await Send.OkAsync(Response, cancellationToken);
    }
}
