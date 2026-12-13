namespace GrpcServer.Handlers.AssignmentImpediment;

// Dapper Repository Advanced
public sealed class GetAssignmentImpedimentByIdHandler(IUnitOfWork unitOfWork, ILogger<GetAssignmentImpedimentByIdHandler> logger)
    : ICommandHandler<GetAssignmentImpedimentByIdCommand, GetAssignmentImpedimentByIdResult>
{
    public Task<GetAssignmentImpedimentByIdResult> ExecuteAsync(GetAssignmentImpedimentByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.AssignmentImpediment, GetAssignmentImpedimentByIdResult>(
            logger,
            "AssignmentImpediment",
            command.Id,
            static entity => new() { Success = true, Message = "AssignmentImpediment fetched successfully.", AssignmentImpediment = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
