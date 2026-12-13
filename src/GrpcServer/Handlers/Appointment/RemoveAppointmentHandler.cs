namespace GrpcServer.Handlers.Appointment;

// Dapper Repository Advanced
public sealed class RemoveAppointmentHandler(IUnitOfWork unitOfWork, ILogger<RemoveAppointmentHandler> logger)
    : ICommandHandler<RemoveAppointmentCommand, RemoveAppointmentResult>
{
    public Task<RemoveAppointmentResult> ExecuteAsync(RemoveAppointmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync<Domain.Entities.Appointment, RemoveAppointmentResult>(
            logger,
            "Appointment",
            command.Ids,
            static message => new() { Success = true, Message = message },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
