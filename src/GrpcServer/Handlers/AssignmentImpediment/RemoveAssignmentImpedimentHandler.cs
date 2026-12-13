namespace GrpcServer.Handlers.AssignmentImpediment;

// Dapper Repository Advanced
public sealed class RemoveAssignmentImpedimentHandler(IUnitOfWork unitOfWork, ILogger<RemoveAssignmentImpedimentHandler> logger)
    : ICommandHandler<RemoveAssignmentImpedimentCommand, RemoveAssignmentImpedimentResult>
{
    public Task<RemoveAssignmentImpedimentResult> ExecuteAsync(RemoveAssignmentImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.AssignmentImpediment, RemoveAssignmentImpedimentResult>(
            logger,
            "AssignmentImpediment",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
