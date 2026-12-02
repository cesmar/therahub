using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TheraHub.Application.Abstractions.Persistence;
using TheraHub.Application.Abstractions.Results;
using TheraHub.Application.Abstractions.Tenancy;
using TheraHub.Domain.Common;
using TheraHub.Domain.Entities;
using TheraHub.Infrastructure.Persistence.Configurations;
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

    // Referenced (not captured) by tenant query filters — see AppUserConfiguration/PsychologistConfiguration.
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
        builder.ApplyConfiguration(new AppUserConfiguration(this));
        builder.ApplyConfiguration(new PsychologistConfiguration(this));

        // Applied once for every root entity deriving from BaseAuditableEntity, so a new entity
        // never needs to remember to configure this itself.
        foreach (var entityType in builder.Model.GetEntityTypes()
                     .Where(t => t.BaseType == null && typeof(BaseAuditableEntity).IsAssignableFrom(t.ClrType)))
        {
            entityType.GetProperty(nameof(BaseAuditableEntity.CreatedBy)).SetMaxLength(100);
            entityType.GetProperty(nameof(BaseAuditableEntity.UpdatedBy)).SetMaxLength(100);
        }
    }
}
