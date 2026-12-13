namespace GrpcServer.Handlers.AssignmentImpediment;

// Dapper Repository Advanced
public sealed class UpdateAssignmentImpedimentHandler(IUnitOfWork unitOfWork, ILogger<UpdateAssignmentImpedimentHandler> logger)
    : ICommandHandler<UpdateAssignmentImpedimentCommand, UpdateAssignmentImpedimentResult>
{
    public Task<UpdateAssignmentImpedimentResult> ExecuteAsync(UpdateAssignmentImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.AssignmentImpediment, UpdateAssignmentImpedimentResult>(
            logger,
            "AssignmentImpediment",
            command.Id,
            entity => Domain.Entities.AssignmentImpediment.Update(entity, command.Description, command.AssignmentId, command.ImpedimentId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
