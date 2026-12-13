using Application.Common.Security;
using Domain.Common;
using Domain.Common.Security;

namespace Application.Unit.Tests;

public class CreateProjectHandlerTests
{
    [Test]
    public async Task ExecuteAsync_ShouldThrowDomainException_WhenNameIsEmpty()
    {
        var store = A.Fake<IProjectCreateStore>();
        var handler = new CreateProjectHandler(store, StaticCurrentUser.System, NullLogger<CreateProjectHandler>.Instance);

        var error = await Should.ThrowAsync<DomainException>(() =>
            handler.ExecuteAsync(new CreateProjectRequest(Guid.CreateVersion7(), " ", Guid.CreateVersion7())));

        error.Field.ShouldBe("Name");
        error.Message.ShouldBe("Name is required.");
        A.CallTo(() => store.ExistsAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ExecuteAsync_ShouldThrowDomainException_WhenOrganizationIdIsEmpty()
    {
        var store = A.Fake<IProjectCreateStore>();
        var handler = new CreateProjectHandler(store, StaticCurrentUser.System, NullLogger<CreateProjectHandler>.Instance);

        var error = await Should.ThrowAsync<DomainException>(() =>
            handler.ExecuteAsync(new CreateProjectRequest(Guid.CreateVersion7(), "New Project", Guid.Empty)));

        error.Field.ShouldBe("OrganizationId");
        error.Message.ShouldBe("OrganizationId is required.");
        A.CallTo(() => store.ExistsAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ExecuteAsync_ShouldAuthorizeBeforeValidatingOrCheckingIdExistence()
    {
        var store = A.Fake<IProjectCreateStore>();
        var guard = A.Fake<IAccessGuard>();
        A.CallTo(() => guard.EnsureCanWriteAsync(A<AccessTarget>._, AccessOperation.Create, A<DatabaseSession>._, A<CancellationToken>._))
            .ThrowsAsync(new AccessDeniedException("Authentication is required."));
        var handler = new CreateProjectHandler(store, new StaticCurrentUser(null, false, false), NullLogger<CreateProjectHandler>.Instance, guard);

        await Should.ThrowAsync<AccessDeniedException>(() =>
            handler.ExecuteAsync(new CreateProjectRequest(Guid.CreateVersion7(), " ", Guid.Empty)));

        A.CallTo(() => store.ExistsAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ExecuteAsync_ShouldSkipExistsProbe_WhenIdIsEmpty()
    {
        var store = A.Fake<IProjectCreateStore>();
        var organizationId = Guid.CreateVersion7();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._))
            .ReturnsLazily((Project project, Guid? _, CancellationToken _) => project);
        var handler = new CreateProjectHandler(store, StaticCurrentUser.System, NullLogger<CreateProjectHandler>.Instance);

        var result = await handler.ExecuteAsync(new CreateProjectRequest(Guid.Empty, "Generated Id Project", organizationId));

        result.Success.ShouldBeTrue();
        result.Project.ShouldNotBeNull();
        result.Project.Id.ShouldNotBe(Guid.Empty);
        A.CallTo(() => store.ExistsAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ExecuteAsync_ShouldReturnConflict_WhenProjectIdAlreadyExists()
    {
        var projectId = Guid.CreateVersion7();
        var store = A.Fake<IProjectCreateStore>();
        A.CallTo(() => store.ExistsAsync(projectId, A<CancellationToken>._)).Returns(true);
        var handler = new CreateProjectHandler(store, StaticCurrentUser.System, NullLogger<CreateProjectHandler>.Instance);

        var result = await handler.ExecuteAsync(new CreateProjectRequest(projectId, "Existing Project", Guid.CreateVersion7()));

        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("this Id is already in use!");
        result.IdInUse.ShouldBeTrue();
        result.Project.ShouldBeNull();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ExecuteAsync_ShouldCreateProject_WhenProjectIdIsAvailable()
    {
        var projectId = Guid.CreateVersion7();
        var organizationId = Guid.CreateVersion7();
        var createdProject = Project.Create("New Project", organizationId, projectId);
        var store = A.Fake<IProjectCreateStore>();
        A.CallTo(() => store.ExistsAsync(projectId, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => store.AddAsync(A<Project>.That.Matches(project =>
                project.Id == projectId &&
                project.Name == "New Project" &&
                project.OrganizationId == organizationId),
            null,
            A<CancellationToken>._)).Returns(createdProject);
        var handler = new CreateProjectHandler(store, StaticCurrentUser.System, NullLogger<CreateProjectHandler>.Instance);

        var result = await handler.ExecuteAsync(new CreateProjectRequest(projectId, "New Project", organizationId));

        result.Success.ShouldBeTrue();
        result.Message.ShouldBe("Project created successfully.");
        result.Project.ShouldNotBeNull();
        result.Project.Id.ShouldBe(projectId);
        result.Project.Name.ShouldBe("New Project");
        result.Project.OrganizationId.ShouldBe(organizationId);
    }

    [Test]
    public async Task ExecuteAsync_ShouldMakeTheCallingUserAMember_WhenARealUserCreatesTheProject()
    {
        var userId = Guid.CreateVersion7();
        var store = A.Fake<IProjectCreateStore>();
        A.CallTo(() => store.AddAsync(A<Project>._, A<Guid?>._, A<CancellationToken>._))
            .ReturnsLazily((Project project, Guid? _, CancellationToken _) => project);
        var handler = new CreateProjectHandler(store, StaticCurrentUser.Member(userId), NullLogger<CreateProjectHandler>.Instance);

        var result = await handler.ExecuteAsync(new CreateProjectRequest(Guid.CreateVersion7(), "Member project", Guid.CreateVersion7()));

        result.Success.ShouldBeTrue();
        A.CallTo(() => store.AddAsync(A<Project>._, userId, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }
}
