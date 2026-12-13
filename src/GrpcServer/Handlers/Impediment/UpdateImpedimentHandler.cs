namespace GrpcServer.Handlers.Impediment;

// Dapper Repository Advanced
public sealed class UpdateImpedimentHandler(IUnitOfWork unitOfWork, ILogger<UpdateImpedimentHandler> logger)
    : ICommandHandler<UpdateImpedimentCommand, UpdateImpedimentResult>
{
    public Task<UpdateImpedimentResult> ExecuteAsync(UpdateImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Impediment, UpdateImpedimentResult>(
            logger,
            "Impediment",
            command.Id,
            entity => Domain.Entities.Impediment.Update(entity, command.Name),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
