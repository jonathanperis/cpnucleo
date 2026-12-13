namespace Infrastructure.Common.Mappings;

internal sealed class AssignmentMap : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ConfigureBaseEntity();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Guard.NameMaxLength);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(Guard.DescriptionMaxLength);

        builder.HasIndex(x => new { x.StartDate, x.EndDate })
            .HasDatabaseName("IX_Assignments_StartDate_EndDate_Active")
            .HasFilter("\"Active\"");

        builder
            .HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.Workflow)
            .WithMany()
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.AssignmentType)
            .WithMany()
            .HasForeignKey(x => x.AssignmentTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
