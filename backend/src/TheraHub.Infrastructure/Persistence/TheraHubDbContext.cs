using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TheraHub.Application.Abstractions.Persistence;
using TheraHub.Application.Abstractions.Results;
using TheraHub.Application.Abstractions.Tenancy;
using TheraHub.Domain.Common;
using TheraHub.Domain.Entities;
using TheraHub.Infrastructure.Persistence.Errors;

namespace TheraHub.Infrastructure.Persistence;

public class TheraHubDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentTenant _currentTenant;

    public TheraHubDbContext(DbContextOptions<TheraHubDbContext> options, ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    public DbSet<Practice> Practices => Set<Practice>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Psychologist> Psychologists => Set<Psychologist>();

    private const string TenantFilter = "Tenant";
    private const string SoftDeleteFilter = "SoftDelete";

    // Referenced (not captured) by the "Tenant" query filters built in OnModelCreating.
    // EF Core rebinds expressions rooted at a DbContext-typed member to the current context instance at
    // query time, even though the model itself is built once and cached. Capturing ICurrentTenant directly
    // in the filter would bake in whichever instance happened to build the model.
    public int CurrentPracticeId => _currentTenant.PracticeId;

    public async Task<Result<Unit>> SaveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
        catch (DbUpdateException exception)
        {
            var error = DbExceptionTranslator.Translate(exception);
            if (error is null)
                throw;

            DiscardFailedEntries(exception);
            return error;
        }
    }

    // After a failed save the tracked entries keep their pending state and would be retried on the next
    // save. Detach the ones that failed so the context stays usable.
    private void DiscardFailedEntries(DbUpdateException exception)
    {
        if (exception.Entries.Count == 0)
        {
            ChangeTracker.Clear();
            return;
        }

        foreach (var entry in exception.Entries)
            entry.State = EntityState.Detached;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Applied once for every root entity, so a new entity never needs to remember to configure this
        // itself: the audit column lengths and the two named query filters ("Tenant" and "SoftDelete").
        // EF Core does not allow mixing named and unnamed filters on one entity, so both are named.
        foreach (var entityType in builder.Model.GetEntityTypes().Where(t => t.BaseType == null).ToList())
        {
            var clrType = entityType.ClrType;

            if (typeof(BaseAuditableEntity).IsAssignableFrom(clrType))
            {
                entityType.GetProperty(nameof(BaseAuditableEntity.CreatedBy)).SetMaxLength(100);
                entityType.GetProperty(nameof(BaseAuditableEntity.UpdatedBy)).SetMaxLength(100);

                InvokeGeneric(nameof(ApplySoftDeleteFilter), clrType, builder);
            }

            if (typeof(ITenantEntity).IsAssignableFrom(clrType))
                InvokeGeneric(nameof(ApplyTenantFilter), clrType, builder);
        }

        // Practice is the tenant itself: its primary key is the tenant id.
        builder.Entity<Practice>().HasQueryFilter(TenantFilter, p => p.Id == CurrentPracticeId);
    }

    private void InvokeGeneric(string methodName, Type entityType, ModelBuilder builder) =>
        typeof(TheraHubDbContext)
            .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!
            .MakeGenericMethod(entityType)
            .Invoke(this, [builder]);

    // EF.Property keeps the expression free of casts to ITenantEntity / BaseAuditableEntity.
    private void ApplyTenantFilter<TEntity>(ModelBuilder builder) where TEntity : class =>
        builder.Entity<TEntity>().HasQueryFilter(
            TenantFilter,
            e => EF.Property<int>(e, nameof(ITenantEntity.PracticeId)) == CurrentPracticeId);

    private void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : class =>
        builder.Entity<TEntity>().HasQueryFilter(
            SoftDeleteFilter,
            e => !EF.Property<bool>(e, nameof(BaseAuditableEntity.IsDeleted)));
}
