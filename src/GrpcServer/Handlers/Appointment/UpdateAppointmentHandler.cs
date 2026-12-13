namespace GrpcServer.Handlers.Appointment;

// Dapper Repository Advanced
public sealed class UpdateAppointmentHandler(IUnitOfWork unitOfWork, ILogger<UpdateAppointmentHandler> logger)
    : ICommandHandler<UpdateAppointmentCommand, UpdateAppointmentResult>
{
    public Task<UpdateAppointmentResult> ExecuteAsync(UpdateAppointmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.UpdateAsync<Domain.Entities.Appointment, UpdateAppointmentResult>(
            logger,
            "Appointment",
            command.Id,
            entity => Domain.Entities.Appointment.Update(entity, command.Description, command.KeepDate, command.AmountHours, command.AssignmentId, command.UserId),
            static (success, message) => new() { Success = success, Message = message },
            cancellationToken);
}
