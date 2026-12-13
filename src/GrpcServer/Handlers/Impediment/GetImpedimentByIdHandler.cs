namespace GrpcServer.Handlers.Impediment;

// Dapper Repository Advanced
public sealed class GetImpedimentByIdHandler(IUnitOfWork unitOfWork, ILogger<GetImpedimentByIdHandler> logger)
    : ICommandHandler<GetImpedimentByIdCommand, GetImpedimentByIdResult>
{
    public Task<GetImpedimentByIdResult> ExecuteAsync(GetImpedimentByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Impediment, GetImpedimentByIdResult>(
            logger,
            "Impediment",
            command.Id,
            static entity => new() { Success = true, Message = "Impediment fetched successfully.", Impediment = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
