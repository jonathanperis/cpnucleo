namespace WebApi.Endpoints.Appointment;

/// <summary>
/// Appointment endpoints share their OpenAPI tag and listing notification processor here.
/// </summary>
public sealed class AppointmentGroup : Group
{
    public AppointmentGroup() => Configure("", endpoint =>
    {
        endpoint.Description(x => x.WithTags("Appointments"));
        endpoint.PostProcessor<ListingNotificationPostProcessor>(Order.After);
    });
}
