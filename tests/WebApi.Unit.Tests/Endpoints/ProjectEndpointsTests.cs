namespace WebApi.Unit.Tests.Endpoints;

[TestFixture]
public class ProjectEndpointsTests
{
    [Test]
    public async Task GetProjectById_WithValidId_ShouldReturnProject()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("Test Project", organizationId, projectId);
        
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId))
            .Returns(Task.FromResult<Project?>(project));

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.GetProjectById.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.GetProjectById.Request { Id = projectId };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Project.ShouldNotBeNull();
        ep.Response.Project.Id.ShouldBe(projectId);
        ep.Response.Project.Name.ShouldBe("Test Project");
    }

    [Test]
    public async Task GetProjectById_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId))
            .Returns(Task.FromResult<Project?>(null));

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.GetProjectById.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.GetProjectById.Request { Id = projectId };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task CreateProject_WithValidData_ShouldCreateProject()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("New Project", organizationId, projectId);
        
        var fakeStore = A.Fake<IProjectCreateStore>();
        A.CallTo(() => fakeStore.ExistsAsync(projectId, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => fakeStore.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._)).Returns(project);
        var handler = new Application.Features.Projects.CreateProject.CreateProjectHandler(
            fakeStore,
            Application.Common.Security.StaticCurrentUser.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Application.Features.Projects.CreateProject.CreateProjectHandler>.Instance);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.CreateProject.Endpoint>(handler);
        var req = new WebApi.Endpoints.Project.CreateProject.Request
        {
            Id = projectId,
            Name = "New Project",
            OrganizationId = organizationId
        };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.ValidationFailed.ShouldBeFalse();
        ep.Response.ShouldNotBeNull();
        ep.Response.Project.ShouldNotBeNull();
        ep.Response.Project.Name.ShouldBe("New Project");
    }

    [Test]
    public async Task CreateProject_WithExistingId_ShouldFailValidation()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        
        var fakeStore = A.Fake<IProjectCreateStore>();
        A.CallTo(() => fakeStore.ExistsAsync(projectId, A<CancellationToken>._)).Returns(true);
        var handler = new Application.Features.Projects.CreateProject.CreateProjectHandler(
            fakeStore,
            Application.Common.Security.StaticCurrentUser.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Application.Features.Projects.CreateProject.CreateProjectHandler>.Instance);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.CreateProject.Endpoint>(handler);
        var req = new WebApi.Endpoints.Project.CreateProject.Request
        {
            Id = projectId,
            Name = "New Project",
            OrganizationId = organizationId
        };

        // Act & Assert
        await Should.ThrowAsync<ValidationFailureException>(() => ep.HandleAsync(req, default));
    }

    [Test]
    public async Task UpdateProject_WithValidData_ShouldUpdateProject()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("Original Project", organizationId, projectId);
        
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId)).Returns(Task.FromResult<Project?>(project));
        A.CallTo(() => fakeRepository.UpdateAsync(A<Project>._)).Returns(Task.FromResult(true));

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.UpdateProject.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.UpdateProject.Request
        {
            Id = projectId,
            Name = "Updated Project",
            OrganizationId = organizationId
        };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
    }

    [Test]
    public async Task UpdateProject_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId)).Returns(Task.FromResult<Project?>(null));

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.UpdateProject.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.UpdateProject.Request
        {
            Id = projectId,
            Name = "Updated Project",
            OrganizationId = organizationId
        };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task UpdateProject_WithStaleExpectedVersion_ShouldReturnConflict()
    {
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("Original Project", organizationId, projectId);
        var staleVersion = project.CreatedAt.AddMinutes(-5);

        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId, A<CancellationToken>._)).Returns(project);
        A.CallTo(() => fakeRepository.UpdateIfVersionAsync(A<Project>._, staleVersion, A<CancellationToken>._)).Returns(UpdateOutcome.VersionConflict);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.UpdateProject.Endpoint>(fakeRepository);
        await ep.HandleAsync(new WebApi.Endpoints.Project.UpdateProject.Request
        {
            Id = projectId,
            Name = "Updated Project",
            OrganizationId = organizationId,
            ExpectedVersion = staleVersion
        }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Test]
    public async Task UpdateProject_WithExpectedVersion_WhenRowNotFoundOrInvisible_ShouldReturnNotFound()
    {
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("Original Project", organizationId, projectId);

        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId, A<CancellationToken>._)).Returns(project);
        A.CallTo(() => fakeRepository.UpdateIfVersionAsync(A<Project>._, project.CreatedAt, A<CancellationToken>._)).Returns(UpdateOutcome.NotFound);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.UpdateProject.Endpoint>(fakeRepository);
        await ep.HandleAsync(new WebApi.Endpoints.Project.UpdateProject.Request
        {
            Id = projectId,
            Name = "Updated Project",
            OrganizationId = organizationId,
            ExpectedVersion = project.CreatedAt
        }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task UpdateProject_WithoutExpectedVersion_WhenConcurrentDeleteReturnsFalse_ShouldReturnNotFound()
    {
        var projectId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project = Project.Create("Original Project", organizationId, projectId);

        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetByIdAsync(projectId, A<CancellationToken>._)).Returns(project);
        A.CallTo(() => fakeRepository.UpdateAsync(A<Project>._, A<CancellationToken>._)).Returns(false);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.UpdateProject.Endpoint>(fakeRepository);
        await ep.HandleAsync(new WebApi.Endpoints.Project.UpdateProject.Request
        {
            Id = projectId,
            Name = "Updated Project",
            OrganizationId = organizationId
        }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task RemoveProject_WithValidId_ShouldDeleteProject()
    {
        // Arrange
        var projectId = Guid.NewGuid();

        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IEnumerable<Guid>>._, A<CancellationToken>._)).Returns(true);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.RemoveProject.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.RemoveProject.RemoveProjectRequest { Ids = new List<Guid> { projectId } };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IEnumerable<Guid>>.That.IsSameSequenceAs(new[] { projectId }), A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task RemoveProject_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var projectId = Guid.NewGuid();

        // The batch removal reports false when any id is missing; nothing is removed.
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IEnumerable<Guid>>._, A<CancellationToken>._)).Returns(false);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.RemoveProject.Endpoint>(fakeRepository);
        var req = new WebApi.Endpoints.Project.RemoveProject.RemoveProjectRequest { Ids = new List<Guid> { projectId } };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task RestoreProject_WithValidId_ShouldRestoreProject()
    {
        var projectId = Guid.NewGuid();
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.RestoreManyAsync(A<IEnumerable<Guid>>._, A<CancellationToken>._)).Returns(true);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.RestoreProject.Endpoint>(fakeRepository);
        await ep.HandleAsync(new WebApi.Endpoints.Project.RestoreProject.RestoreProjectRequest { Ids = [projectId, projectId] }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(200);
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
        A.CallTo(() => fakeRepository.RestoreManyAsync(A<IEnumerable<Guid>>.That.IsSameSequenceAs(new[] { projectId }), A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task RestoreProject_WithInvalidId_ShouldReturnNotFound()
    {
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.RestoreManyAsync(A<IEnumerable<Guid>>._, A<CancellationToken>._)).Returns(false);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.RestoreProject.Endpoint>(fakeRepository);
        await ep.HandleAsync(new WebApi.Endpoints.Project.RestoreProject.RestoreProjectRequest { Ids = [Guid.NewGuid()] }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task ListProjects_ShouldReturnPaginatedResults()
    {
        // Arrange
        var projectId1 = Guid.NewGuid();
        var projectId2 = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var project1 = Project.Create("Project 1", organizationId, projectId1);
        var project2 = Project.Create("Project 2", organizationId, projectId2);
        
        var paginatedResult = new PaginatedResult<Project?>
        {
            Data = new List<Project?> { project1, project2 },
            TotalCount = 2,
            PageNumber = 1,
            PageSize = 10
        };
        
        var fakeRepository = A.Fake<IProjectRepository>();
        A.CallTo(() => fakeRepository.GetAllAsync(A<PaginationParams>._))
            .Returns(Task.FromResult(paginatedResult));

        var ep = TestEndpoints.Create<WebApi.Endpoints.Project.ListProjects.Endpoint>(fakeRepository);

        var req = new WebApi.Endpoints.Project.ListProjects.Request
        {
            Pagination = new PaginationParams { PageNumber = 1, PageSize = 10, SortColumn = "Id", SortOrder = "ASC" }
        };

        // Act
        await ep.HandleAsync(req, default);
        var rsp = ep.Response;

        // Assert
        rsp.ShouldNotBeNull();
        rsp.Result.ShouldNotBeNull();
        rsp.Result.Data.ShouldNotBeNull();
        rsp.Result.Data.Count().ShouldBe(2);
        rsp.Result.TotalCount.ShouldBe(2);
        rsp.Result.PageNumber.ShouldBe(1);
        rsp.Result.PageSize.ShouldBe(10);
    }
}
