namespace Infrastructure.Common.Mappings;

internal sealed class OrganizationMap : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Guard.NameMaxLength);

        builder.Property(x => x.Description)
            .HasMaxLength(Guard.DescriptionMaxLength);
    }
}
