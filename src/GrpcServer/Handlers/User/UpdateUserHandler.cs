namespace GrpcServer.Handlers.User;

// Dapper Repository Advanced
public sealed class UpdateUserHandler(IUnitOfWork unitOfWork, ILogger<UpdateUserHandler> logger, IPasswordHasher passwordHasher)
    : ICommandHandler<UpdateUserCommand, UpdateUserResult>
{
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = Common.Security.UserAdministration.Policy)]
    public Task<UpdateUserResult> ExecuteAsync(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        // Same semantics as REST: null or empty keeps the current password; whitespace hits PasswordPolicy.
        PasswordHash? passwordHash = null;
        if (!string.IsNullOrEmpty(command.Password))
        {
            PasswordPolicy.Validate(command.Password);
            // Hash before opening the DB transaction so 64 MiB Argon2id never holds a pooled connection open.
            if (command.Id != Guid.Empty)
            {
                passwordHash = passwordHasher.Hash(command.Password);
            }
        }

        return unitOfWork.UpdateAsync<Domain.Entities.User, UpdateUserResult>(
            logger,
            "User",
            command.Id,
            entity => Domain.Entities.User.Update(entity, command.Name, command.Login, passwordHash),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
    }
}
