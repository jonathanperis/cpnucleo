namespace GrpcServer.Contracts.Commands.User;

/// <summary>
/// Command model for updating a user.
/// </summary>
public class UpdateUserCommand : ICommand<UpdateUserResult>
{
    /// <summary>
    /// Gets or sets the unique identifier for the user.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the user.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the new login of the user. Null keeps the current login.
    /// </summary>
    public string? Login { get; set; }

    /// <summary>
    /// Gets or sets the new password of the user. Null or empty keeps the current password.
    /// </summary>
    public string? Password { get; set; }
}

/// <summary>
/// Result model for the updated user.
/// </summary>
public class UpdateUserResult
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
