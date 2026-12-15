using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Infrastructure.Common.Context;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly IConfiguration? _configuration;
    private readonly NpgsqlDataSource? _dataSource;
    private readonly AccessGuardInterceptor? _accessGuard;
    private readonly ICurrentUser _currentUser;

    /// <summary>Request-scoped context sharing the host's singleton <see cref="NpgsqlDataSource"/> pool.</summary>
    public ApplicationDbContext(NpgsqlDataSource dataSource, AccessGuardInterceptor accessGuard, ICurrentUser? currentUser = null)
    {
        _dataSource = dataSource;
        _accessGuard = accessGuard;
        _currentUser = currentUser ?? StaticCurrentUser.System;
    }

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

    internal bool HasFullAccess => _currentUser.HasFullAccess;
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
        // Branch on HasFullAccess here (with AccessModeModelCacheKeyFactory caching the two models)
        // so member queries omit `HasFullAccess ||` around EXISTS subqueries, allowing PostgreSQL
        // to pull up sublinks into index-driven semi-joins instead of scanning whole tables.
        modelBuilder.Entity<Impediment>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<Organization>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<AssignmentType>().HasQueryFilter(x => x.Active);
        modelBuilder.Entity<Workflow>().HasQueryFilter(x => x.Active);

        if (HasFullAccess)
        {
            modelBuilder.Entity<User>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<Project>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<Assignment>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<UserProject>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<Appointment>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<AssignmentImpediment>().HasQueryFilter(x => x.Active);
            modelBuilder.Entity<UserAssignment>().HasQueryFilter(x => x.Active);
        }
        else
        {
            modelBuilder.Entity<User>().HasQueryFilter(x => x.Active && x.Id == CurrentUserId);

            modelBuilder.Entity<Project>().HasQueryFilter(x =>
                x.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == x.Id && up.UserId == CurrentUserId && up.Active));

            modelBuilder.Entity<Assignment>().HasQueryFilter(x =>
                x.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == x.ProjectId && up.UserId == CurrentUserId && up.Active));

            modelBuilder.Entity<UserProject>().HasQueryFilter(x =>
                x.Active && Set<UserProject>().IgnoreQueryFilters()
                    .Any(up => up.ProjectId == x.ProjectId && up.UserId == CurrentUserId && up.Active));

            modelBuilder.Entity<Appointment>().HasQueryFilter(x =>
                x.Active && Set<Assignment>().IgnoreQueryFilters()
                    .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                        .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active)));

            modelBuilder.Entity<AssignmentImpediment>().HasQueryFilter(x =>
                x.Active && Set<Assignment>().IgnoreQueryFilters()
                    .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                        .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active)));

            modelBuilder.Entity<UserAssignment>().HasQueryFilter(x =>
                x.Active && Set<Assignment>().IgnoreQueryFilters()
                    .Any(a => a.Id == x.AssignmentId && a.Active && Set<UserProject>().IgnoreQueryFilters()
                        .Any(up => up.ProjectId == a.ProjectId && up.UserId == CurrentUserId && up.Active)));
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            if (_dataSource is not null)
                optionsBuilder.UseNpgsql(_dataSource);
            else
                optionsBuilder.UseNpgsql(_configuration?.GetValue<string>("DB_CONNECTION_STRING"));
        }

        optionsBuilder.ReplaceService<IModelCacheKeyFactory, AccessModeModelCacheKeyFactory>();

        if (_accessGuard is not null) optionsBuilder.AddInterceptors(_accessGuard);
    }

    public new async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <summary>Caches at most two compiled models per context type: full-access and member-scoped.</summary>
    internal sealed class AccessModeModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) => context is ApplicationDbContext db
            ? (context.GetType(), db.HasFullAccess, designTime)
            : (context.GetType(), designTime);
    }
}
