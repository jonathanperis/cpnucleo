namespace WebApi.Endpoints.User.UpdateUser;

/// <summary>
/// Request model for updating an user.
/// </summary>
public class Request
{
    /// <summary>
    /// Gets or sets the unique identifier for the user.
    /// </summary>
    [DefaultValue("873eea4b-55c9-46a6-9512-4d59a77ad28b")]
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the user.
    /// </summary>
    [DefaultValue("Updated User")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the login of the user.
    /// </summary>
    [DefaultValue("updated-user")]
    public string? Login { get; set; }

    /// <summary>
    /// Gets or sets the password of the user.
    /// </summary>
    [DefaultValue("VerySecret@123")]
    public string? Password { get; set; }

    public class Validator : Validator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Id is required.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required.");

            RuleFor(x => x.Password!)
                .Must(PasswordPolicy.IsSatisfiedBy).WithMessage(PasswordPolicy.Description)
                .When(x => !string.IsNullOrEmpty(x.Password));
        }
    }
}

/// <summary>
/// Response model for the updated user.
/// </summary>
public class Response : IWriteOutcome
{
    /// <summary>
    /// Gets or sets a value indicating whether the update was successful.
    /// </summary>
    public bool Success { get; set; }
}
