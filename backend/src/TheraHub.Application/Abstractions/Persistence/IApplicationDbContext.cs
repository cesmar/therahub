using Microsoft.EntityFrameworkCore;
using TheraHub.Application.Abstractions.Results;
using TheraHub.Domain.Entities;

namespace TheraHub.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    DbSet<Practice> Practices { get; }
    DbSet<AppUser> AppUsers { get; }
    DbSet<Psychologist> Psychologists { get; }

    /// <summary>
    /// Saves pending changes. Known database failures (business triggers, unique indexes,
    /// constraints) come back as an <see cref="Error"/>; any other exception is rethrown.
    /// </summary>
    Task<Result<Unit>> SaveAsync(CancellationToken cancellationToken = default);
}
