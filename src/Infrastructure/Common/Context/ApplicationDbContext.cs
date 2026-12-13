namespace Infrastructure.Common.Context;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly IConfiguration? _configuration;
    private readonly AccessGuardInterceptor? _accessGuard;
    private readonly ICurrentUser _currentUser;

    /// <summary>Request-scoped context: every save is authorized by <see cref="AccessGuardInterceptor"/> and reads are filtered by <see cref="ResourceAccess"/>.</summary>
    public ApplicationDbContext(IConfiguration configuration, AccessGuardInterceptor accessGuard, ICurrentUser? currentUser = null)
    {
        _configuration = configuration;
        _accessGuard = accessGuard;
        _currentUser = currentUser ?? StaticCurrentUser.System;
    }

    /// <summary>Trusted tooling context (migrations, seeding, tests) configured explicitly.</summary>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
        _currentUser = StaticCurrentUser.System;
    }

    private bool HasFullAccess => _currentUser.HasFullAccess;
    private Guid CurrentUserId => _currentUser.UserId ?? Guid.Empty;

    public DbSet<Impediment> Impediments => Set<Impediment>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AssignmentImpediment> AssignmentImpediments => Set<AssignmentImpediment>();
    public DbSet<AssignmentType> AssignmentTypes => Set<AssignmentType>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserProject> UserProjects => Set<UserProject>();
    public DbSet<UserAssignment> UserAssignments => Set<UserAssignment>();
    public DbSet<Workflow> Workflows => Set<Workflow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new ImpedimentMap());
        modelBuilder.ApplyConfiguration(new ProjectMap());
        modelBuilder.ApplyConfiguration(new OrganizationMap());
        modelBuilder.ApplyConfiguration(new AssignmentMap());
        modelBuilder.ApplyConfiguration(new AssignmentImpedimentMap());
        modelBuilder.ApplyConfiguration(new AssignmentTypeMap());
        modelBuilder.ApplyConfiguration(new AppointmentMap());
        modelBuilder.ApplyConfiguration(new UserMap());
        modelBuilder.ApplyConfiguration(new UserProjectMap());
        modelBuilder.ApplyConfiguration(new UserAssignmentMap());
        modelBuilder.ApplyConfiguration(new WorkflowMap());

        // Soft-delete and ResourceAccess read filters match DapperRepository/AccessSql.
        modelBuilder.Entity<Impediment>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<Organization>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<AssignmentType>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<Workflow>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<User>().HasQueryFilter(x => x.Active && (HasFullAccess || x.Id == CurrentUserId));

        modelBuilder.Entity<Project>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<UserProject>().IgnoreQueryFilters()
                .Any(up => up.ProjectId == x.Id && up.UserId == CurrentUserId && up.Active)));

        modelBuilder.Entity<Assignment>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<UserProject>().IgnoreQueryFilters()
                .Any(up => up.ProjectId == x.ProjectId && up.UserId == CurrentUserId && up.Active)));

        modelBuilder.Entity<UserProject>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<UserProject>().IgnoreQueryFilters()
                .Any(up => up.ProjectId == x.ProjectId && up.UserId == CurrentUserId && up.Active)));

        modelBuilder.Entity<Appointment>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<Assignment>().IgnoreQueryFilters()
                .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active))));

        modelBuilder.Entity<AssignmentImpediment>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<Assignment>().IgnoreQueryFilters()
                .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active))));

        modelBuilder.Entity<UserAssignment>().HasQueryFilter(x =>
            x.Active && (HasFullAccess || Set<Assignment>().IgnoreQueryFilters()
                .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active))));
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder
                .UseNpgsql(_configuration?.GetValue<string>("DB_CONNECTION_STRING"));
        }

        if (_accessGuard is not null) optionsBuilder.AddInterceptors(_accessGuard);
    }

    public new async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
    }
}
