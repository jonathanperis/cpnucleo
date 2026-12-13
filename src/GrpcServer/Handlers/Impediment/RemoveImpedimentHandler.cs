namespace GrpcServer.Handlers.Impediment;

// Dapper Repository Advanced
public sealed class RemoveImpedimentHandler(IUnitOfWork unitOfWork, ILogger<RemoveImpedimentHandler> logger)
    : ICommandHandler<RemoveImpedimentCommand, RemoveImpedimentResult>
{
    public Task<RemoveImpedimentResult> ExecuteAsync(RemoveImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Impediment, RemoveImpedimentResult>(
            logger,
            "Impediment",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
