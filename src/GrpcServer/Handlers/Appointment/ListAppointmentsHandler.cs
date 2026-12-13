namespace GrpcServer.Handlers.Appointment;

// Dapper Repository Advanced
public sealed class ListAppointmentsHandler(IUnitOfWork unitOfWork, ILogger<ListAppointmentsHandler> logger)
    : ICommandHandler<ListAppointmentsCommand, ListAppointmentsResult>
{
    public Task<ListAppointmentsResult> ExecuteAsync(ListAppointmentsCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ListAsync<Domain.Entities.Appointment, AppointmentDto, ListAppointmentsResult>(
            logger,
            "Appointments",
            command.Pagination,
            static entity => entity.MapToDto(),
            static (result, message) => new() { Success = true, Message = message, Result = result },
            cancellationToken);
}
