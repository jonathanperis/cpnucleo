using Application.Common.Security;
using Infrastructure.Persistence.Account;
using Npgsql;

namespace WebApi.Unit.Tests.Endpoints;

[TestFixture]
public class AccountEndpointsTests
{
    [Test]
    public async Task GetMe_WhenCallerHasNoSubject_ShouldReturnNotFound()
    {
        await using var dataSource = NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Database=unused");
        var accounts = new AccountStore(dataSource, new StaticCurrentUser(null, false, false));
        var ep = TestEndpoints.Create<WebApi.Endpoints.Account.GetMe.Endpoint>(accounts);

        await ep.HandleAsync(default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task UpdateMe_WhenCallerHasNoSubject_ShouldReturnNotFound()
    {
        await using var dataSource = NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Database=unused");
        var accounts = new AccountStore(dataSource, new StaticCurrentUser(null, false, false));
        var ep = TestEndpoints.Create<WebApi.Endpoints.Account.UpdateMe.Endpoint>(accounts);

        await ep.HandleAsync(new WebApi.Endpoints.Account.UpdateMe.Request { Name = "Updated Name" }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task ChangePassword_WhenCallerHasNoSubject_ShouldReturnNotFound()
    {
        await using var dataSource = NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Database=unused");
        var accounts = new AccountStore(dataSource, new StaticCurrentUser(null, false, false));
        using var throttle = new PasswordChangeThrottle(TimeProvider.System);
        var ep = TestEndpoints.Create<WebApi.Endpoints.Account.ChangePassword.Endpoint>(accounts, A.Fake<IPasswordHasher>(), throttle);

        await ep.HandleAsync(new WebApi.Endpoints.Account.ChangePassword.Request
        {
            CurrentPassword = "Current@123",
            NewPassword = "Changed@123"
        }, default);

        ep.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task UpdateMeValidator_ShouldRequireNonEmptyName()
    {
        var validator = new WebApi.Endpoints.Account.UpdateMe.Request.Validator();

        (await validator.ValidateAsync(new WebApi.Endpoints.Account.UpdateMe.Request { Name = "" })).IsValid.ShouldBeFalse();
        (await validator.ValidateAsync(new WebApi.Endpoints.Account.UpdateMe.Request { Name = "Ada Lovelace" })).IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task ChangePasswordValidator_ShouldEnforceRequiredNewPasswordBoundsAndDifference()
    {
        var validator = new WebApi.Endpoints.Account.ChangePassword.Request.Validator();

        var emptyNew = await validator.ValidateAsync(new WebApi.Endpoints.Account.ChangePassword.Request
        {
            CurrentPassword = "Current@123",
            NewPassword = ""
        });
        emptyNew.IsValid.ShouldBeFalse();
        emptyNew.Errors.ShouldContain(e => e.PropertyName == nameof(WebApi.Endpoints.Account.ChangePassword.Request.NewPassword));

        var samePassword = await validator.ValidateAsync(new WebApi.Endpoints.Account.ChangePassword.Request
        {
            CurrentPassword = "Current@123",
            NewPassword = "Current@123"
        });
        samePassword.IsValid.ShouldBeFalse();

        var oversizedCurrent = await validator.ValidateAsync(new WebApi.Endpoints.Account.ChangePassword.Request
        {
            CurrentPassword = new string('A', PasswordPolicy.MaximumLength + 1),
            NewPassword = "Changed@123"
        });
        oversizedCurrent.IsValid.ShouldBeFalse();

        var valid = await validator.ValidateAsync(new WebApi.Endpoints.Account.ChangePassword.Request
        {
            CurrentPassword = "Current@123",
            NewPassword = "Changed@123"
        });
        valid.IsValid.ShouldBeTrue();
    }
}
