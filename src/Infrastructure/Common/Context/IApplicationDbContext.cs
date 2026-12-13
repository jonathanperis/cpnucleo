namespace Infrastructure.Common.Context;

public interface IApplicationDbContext
{
    DbSet<Impediment> Impediments { get; }
    DbSet<Project> Projects { get; }
    DbSet<Organization> Organizations { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<AssignmentImpediment> AssignmentImpediments { get; }
    DbSet<AssignmentType> AssignmentTypes { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<User> Users { get; }
    DbSet<UserProject> UserProjects { get; }
    DbSet<UserAssignment> UserAssignments { get; }
    DbSet<Workflow> Workflows { get; }

    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}
