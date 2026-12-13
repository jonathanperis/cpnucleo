namespace Infrastructure.Common.Mappings;

internal sealed class AssignmentTypeMap : IEntityTypeConfiguration<AssignmentType>
{
    public void Configure(EntityTypeBuilder<AssignmentType> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Guard.NameMaxLength);
    }
}
