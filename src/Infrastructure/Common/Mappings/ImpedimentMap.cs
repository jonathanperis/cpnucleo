namespace Infrastructure.Common.Mappings;

internal sealed class ImpedimentMap : IEntityTypeConfiguration<Impediment>
{
    public void Configure(EntityTypeBuilder<Impediment> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Guard.NameMaxLength);
    }
}
