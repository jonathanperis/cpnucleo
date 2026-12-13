namespace Infrastructure.Common.Mappings;

internal sealed class AppointmentMap : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(Guard.DescriptionMaxLength);

        builder.HasIndex(x => x.KeepDate)
            .HasDatabaseName("IX_Appointments_KeepDate_Active")
            .HasFilter("\"Active\"");

        builder
            .HasOne(x => x.Assignment)
            .WithMany()
            .HasForeignKey(x => x.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
