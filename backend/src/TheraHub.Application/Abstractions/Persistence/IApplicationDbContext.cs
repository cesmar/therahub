using TheraHub.Application.Abstractions.Results;

namespace TheraHub.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    /// <summary>
    /// Saves pending changes. Known database failures (business triggers, unique indexes,
    /// constraints) come back as an <see cref="Error"/>; any other exception is rethrown.
    /// </summary>
    Task<Result<Unit>> SaveAsync(CancellationToken cancellationToken = default);
}
