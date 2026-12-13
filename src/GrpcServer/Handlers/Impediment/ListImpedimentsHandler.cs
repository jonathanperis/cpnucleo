namespace GrpcServer.Handlers.Impediment;

// Dapper Repository Advanced
public sealed class ListImpedimentsHandler(IUnitOfWork unitOfWork, ILogger<ListImpedimentsHandler> logger)
    : ICommandHandler<ListImpedimentsCommand, ListImpedimentsResult>
{
    public Task<ListImpedimentsResult> ExecuteAsync(ListImpedimentsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Impediment, ImpedimentDto, ListImpedimentsResult>(
            logger,
            "Impediments",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
