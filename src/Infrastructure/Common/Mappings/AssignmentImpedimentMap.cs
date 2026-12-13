namespace Infrastructure.Common.Mappings;

internal sealed class AssignmentImpedimentMap : IEntityTypeConfiguration<AssignmentImpediment>
{
    public void Configure(EntityTypeBuilder<AssignmentImpediment> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(Guard.DescriptionMaxLength);

        builder
            .HasOne(x => x.Assignment)
            .WithMany()
            .HasForeignKey(x => x.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.Impediment)
            .WithMany()
            .HasForeignKey(x => x.ImpedimentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
