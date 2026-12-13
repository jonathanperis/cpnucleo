namespace GrpcServer.Handlers.Appointment;

// Dapper Repository Advanced
public sealed class GetAppointmentByIdHandler(IUnitOfWork unitOfWork, ILogger<GetAppointmentByIdHandler> logger)
    : ICommandHandler<GetAppointmentByIdCommand, GetAppointmentByIdResult>
{
    public Task<GetAppointmentByIdResult> ExecuteAsync(GetAppointmentByIdCommand command, CancellationToken cancellationToken) =>
        unitOfWork.GetByIdAsync<Domain.Entities.Appointment, GetAppointmentByIdResult>(
            logger,
            "Appointment",
            command.Id,
            static entity => new() { Success = true, Message = "Appointment fetched successfully.", Appointment = entity.MapToDto() },
            static message => new() { Success = false, Message = message },
            cancellationToken);
}
