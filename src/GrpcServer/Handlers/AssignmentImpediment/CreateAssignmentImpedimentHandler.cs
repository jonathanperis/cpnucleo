namespace GrpcServer.Handlers.AssignmentImpediment;

// Dapper Repository Advanced
public sealed class CreateAssignmentImpedimentHandler(IUnitOfWork unitOfWork, ILogger<CreateAssignmentImpedimentHandler> logger)
    : ICommandHandler<CreateAssignmentImpedimentCommand, CreateAssignmentImpedimentResult>
{
    public Task<CreateAssignmentImpedimentResult> ExecuteAsync(CreateAssignmentImpedimentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "AssignmentImpediment",
            command.Id,
            () => Domain.Entities.AssignmentImpediment.Create(command.Description, command.AssignmentId, command.ImpedimentId, command.Id),
            static entity => new CreateAssignmentImpedimentResult { Success = true, Message = "AssignmentImpediment created successfully.", AssignmentImpediment = entity.MapToDto() },
            static message => new CreateAssignmentImpedimentResult { Success = false, Message = message },
            cancellationToken);
}
