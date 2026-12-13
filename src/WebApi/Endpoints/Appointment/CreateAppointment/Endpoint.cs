namespace WebApi.Endpoints.Appointment.CreateAppointment;

// EF Core
public class Endpoint(IApplicationDbContext dbContext) : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Post("/appointment");
        Group<AppointmentGroup>();
        Description(x => x.NotifyListings(nameof(Domain.Entities.Appointment)));

        Summary(s =>
        {
            s.Summary = "Create a new appointment";
            s.Description = "Creates a new appointment record with the given data and custom Id. Validates uniqueness and returns the created appointment's data.";
        });
    }

    public override async Task HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Id != Guid.Empty)
        {
            Logger.LogInformation("Checking if an appointment entity exists with Id: {AppointmentId}", request.Id);
            var itemExists = await dbContext.Appointments!.IgnoreQueryFilters().AnyAsync(x => x.Id == request.Id, cancellationToken);

            if (itemExists)
            {
                Logger.LogWarning("Appointment Id conflict for Id: {AppointmentId}", request.Id);
                ThrowError(r => r.Id, "this Id is already in use!", StatusCodes.Status409Conflict);
            }
        }

        Logger.LogInformation("Validation passed, proceeding to create new appointment entity.");
        var newItem = Domain.Entities.Appointment.Create(request.Description,
                                                         request.KeepDate,
                                                         request.AmountHours,
                                                         request.AssignmentId,
                                                         request.UserId,
                                                         request.Id);
        Logger.LogInformation("Created new appointment entity with Id: {AppointmentId}", newItem.Id);

        Logger.LogInformation("Adding appointment to repository.");
        await dbContext.Appointments!.AddAsync(newItem, cancellationToken);

        Logger.LogInformation("Committing transaction.");
        await dbContext.SaveChangesAsync(cancellationToken);

        Response.Appointment = newItem.MapToDto();

        await Send.OkAsync(Response, cancellationToken);
    }
}
