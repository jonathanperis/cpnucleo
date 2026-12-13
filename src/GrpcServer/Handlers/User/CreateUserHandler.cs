namespace GrpcServer.Handlers.User;

// Dapper Repository Advanced
public sealed class CreateUserHandler(IUnitOfWork unitOfWork, ILogger<CreateUserHandler> logger, IPasswordHasher passwordHasher)
    : ICommandHandler<CreateUserCommand, CreateUserResult>
{
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = Common.Security.UserAdministration.Policy)]
    public Task<CreateUserResult> ExecuteAsync(CreateUserCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "User",
            command.Id,
            () =>
            {
                PasswordPolicy.Validate(command.Password);
                var passwordHash = passwordHasher.Hash(command.Password);
                return Domain.Entities.User.Create(command.Name, command.Login, passwordHash, command.Id);
            },
            static entity => new CreateUserResult { Success = true, Message = "User created successfully.", User = entity.MapToDto() },
            static message => new CreateUserResult { Success = false, Message = message },
            cancellationToken);
}
