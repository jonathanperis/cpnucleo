namespace GrpcServer.Handlers.Impediment;

// Dapper Repository Advanced
public sealed class CreateImpedimentHandler(IUnitOfWork unitOfWork, ILogger<CreateImpedimentHandler> logger)
    : ICommandHandler<CreateImpedimentCommand, CreateImpedimentResult>
{
    public Task<CreateImpedimentResult> ExecuteAsync(CreateImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "Impediment",
            command.Id,
            () => Domain.Entities.Impediment.Create(command.Name, command.Id),
            static entity => new CreateImpedimentResult { Success = true, Message = "Impediment created successfully.", Impediment = entity.MapToDto() },
            static message => new CreateImpedimentResult { Success = false, Message = message },
            cancellationToken);
}
