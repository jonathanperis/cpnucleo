namespace WebApi.Unit.Tests.Endpoints;

[TestFixture]
public class OrganizationEndpointsTests
{
    [Test]
    public async Task GetOrganizationById_WithValidId_ShouldReturnOrganization()
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        var organization = Organization.Create("Test Organization", "Test Description", organizationId);
        
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.GetByIdAsync(organizationId))
            .Returns(Task.FromResult<Organization?>(organization));

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.GetOrganizationById.Endpoint>(fakeUnitOfWork);
        var req = new WebApi.Endpoints.Organization.GetOrganizationById.Request { Id = organizationId };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Organization.ShouldNotBeNull();
        ep.Response.Organization.Id.ShouldBe(organizationId);
        ep.Response.Organization.Name.ShouldBe("Test Organization");
    }

    [Test]
    public async Task GetOrganizationById_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.GetByIdAsync(organizationId))
            .Returns(Task.FromResult<Organization?>(null));

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.GetOrganizationById.Endpoint>(fakeUnitOfWork);
        var req = new WebApi.Endpoints.Organization.GetOrganizationById.Request { Id = organizationId };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task CreateOrganization_WithValidData_ShouldCreateOrganization()
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        var organization = Organization.Create("New Organization", "New Description", organizationId);
        
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.ExistsAsync(organizationId, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => fakeRepository.AddAsync(A<Organization>._, A<CancellationToken>._)).Returns(organizationId);

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.CreateOrganization.Endpoint>(fakeUnitOfWork);
        var req = new WebApi.Endpoints.Organization.CreateOrganization.Request
        {
            Id = organizationId,
            Name = "New Organization",
            Description = "New Description"
        };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.ValidationFailed.ShouldBeFalse();
        ep.Response.ShouldNotBeNull();
        ep.Response.Organization.ShouldNotBeNull();
        ep.Response.Organization.Name.ShouldBe("New Organization");
        A.CallTo(() => fakeRepository.GetByIdAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task CreateOrganization_WithNullDescription_ShouldPassValidation()
    {
        var validator = new WebApi.Endpoints.Organization.CreateOrganization.Request.Validator();
        var result = await validator.ValidateAsync(new WebApi.Endpoints.Organization.CreateOrganization.Request
        {
            Name = "Organization Without Description",
            Description = null
        });

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task UpdateOrganization_WithValidData_ShouldUpdateOrganization()
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        var organization = Organization.Create("Original Organization", "Original Description", organizationId);
        
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.GetByIdAsync(organizationId)).Returns(Task.FromResult<Organization?>(organization));
        A.CallTo(() => fakeRepository.UpdateAsync(A<Organization>._)).Returns(Task.FromResult(true));

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.UpdateOrganization.Endpoint>(fakeUnitOfWork);
        var req = new WebApi.Endpoints.Organization.UpdateOrganization.Request
        {
            Id = organizationId,
            Name = "Updated Organization",
            Description = "Updated Description"
        };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
        A.CallTo(() => fakeUnitOfWork.BeginTransactionAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task UpdateOrganization_WhenConcurrentDeleteReturnsFalse_ShouldRollbackAndReturnNotFound()
    {
        var organizationId = Guid.NewGuid();
        var organization = Organization.Create("Original Organization", "Original Description", organizationId);

        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.GetByIdAsync(organizationId, A<CancellationToken>._)).Returns(organization);
        A.CallTo(() => fakeRepository.UpdateAsync(A<Organization>._, A<CancellationToken>._)).Returns(false);

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.UpdateOrganization.Endpoint>(fakeUnitOfWork);
        await ep.HandleAsync(new WebApi.Endpoints.Organization.UpdateOrganization.Request
        {
            Id = organizationId,
            Name = "Updated Organization",
            Description = "Updated Description"
        }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
        A.CallTo(() => fakeUnitOfWork.RollbackAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task RestoreOrganization_WithValidIds_ShouldRestoreAndCommit()
    {
        var orgId = Guid.NewGuid();
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.RestoreManyAsync(A<IReadOnlyCollection<Guid>>._, A<CancellationToken>._)).Returns(true);
        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.RestoreOrganization.Endpoint>(fakeUnitOfWork);
        await ep.HandleAsync(new WebApi.Endpoints.Organization.RestoreOrganization.RestoreOrganizationRequest { Ids = [orgId, orgId] }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(200);
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task RestoreOrganization_WhenMissing_ShouldRollbackAndReturnNotFound()
    {
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.RestoreManyAsync(A<IReadOnlyCollection<Guid>>._, A<CancellationToken>._)).Returns(false);
        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.RestoreOrganization.Endpoint>(fakeUnitOfWork);
        await ep.HandleAsync(new WebApi.Endpoints.Organization.RestoreOrganization.RestoreOrganizationRequest { Ids = [Guid.NewGuid()] }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
        A.CallTo(() => fakeUnitOfWork.RollbackAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task RemoveOrganization_WithValidId_ShouldDeleteOrganization()
    {
        // Arrange
        var organizationId = Guid.NewGuid();

        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IReadOnlyCollection<Guid>>._, A<CancellationToken>._)).Returns(true);

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.RemoveOrganization.Endpoint>(fakeUnitOfWork);
        var req = new WebApi.Endpoints.Organization.RemoveOrganization.RemoveOrganizationRequest { Ids = new List<Guid> { organizationId, organizationId } };

        // Act
        await ep.HandleAsync(req, default);

        // Assert
        ep.Response.ShouldNotBeNull();
        ep.Response.Success.ShouldBeTrue();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IReadOnlyCollection<Guid>>.That.IsSameSequenceAs(new[] { organizationId }), A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task RemoveOrganization_WhenAnyIdIsMissing_RollsBackAndReturnsNotFound()
    {
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.RemoveManyAsync(A<IReadOnlyCollection<Guid>>._, A<CancellationToken>._)).Returns(false);
        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.RemoveOrganization.Endpoint>(fakeUnitOfWork);
        await ep.HandleAsync(new WebApi.Endpoints.Organization.RemoveOrganization.RemoveOrganizationRequest { Ids = [Guid.NewGuid()] }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
        A.CallTo(() => fakeUnitOfWork.RollbackAsync(A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => fakeUnitOfWork.CommitAsync(A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Test]
    public async Task ListOrganizations_ShouldReturnPaginatedResults()
    {
        // Arrange
        var organizationId1 = Guid.NewGuid();
        var organizationId2 = Guid.NewGuid();
        var organization1 = Organization.Create("Organization 1", "Description 1", organizationId1);
        var organization2 = Organization.Create("Organization 2", "Description 2", organizationId2);
        
        var paginatedResult = new PaginatedResult<Organization?>
        {
            Data = new List<Organization?> { organization1, organization2 },
            TotalCount = 2,
            PageNumber = 1,
            PageSize = 10
        };
        
        var fakeRepository = A.Fake<IRepository<Organization>>();
        A.CallTo(() => fakeRepository.GetAllAsync(A<PaginationParams>._))
            .Returns(Task.FromResult(paginatedResult));

        var fakeUnitOfWork = A.Fake<IUnitOfWork>();
        A.CallTo(() => fakeUnitOfWork.GetRepository<Organization>()).Returns(fakeRepository);

        var ep = TestEndpoints.Create<WebApi.Endpoints.Organization.ListOrganizations.Endpoint>(fakeUnitOfWork);
        
        var req = new WebApi.Endpoints.Organization.ListOrganizations.Request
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
    }
}
