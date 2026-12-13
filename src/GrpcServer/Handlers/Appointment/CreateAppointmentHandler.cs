namespace GrpcServer.Handlers.Appointment;

// Dapper Repository Advanced
public sealed class CreateAppointmentHandler(IUnitOfWork unitOfWork, ILogger<CreateAppointmentHandler> logger)
    : ICommandHandler<CreateAppointmentCommand, CreateAppointmentResult>
{
    public Task<CreateAppointmentResult> ExecuteAsync(CreateAppointmentCommand command, CancellationToken cancellationToken) =>
        unitOfWork.CreateAsync(
            logger,
            "Appointment",
            command.Id,
            () => Domain.Entities.Appointment.Create(command.Description, command.KeepDate, command.AmountHours, command.AssignmentId, command.UserId, command.Id),
            static entity => new CreateAppointmentResult { Success = true, Message = "Appointment created successfully.", Appointment = entity.MapToDto() },
            static message => new CreateAppointmentResult { Success = false, Message = message },
            cancellationToken);
}
