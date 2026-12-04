using Microsoft.EntityFrameworkCore;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Abstractions.Persistence;
using TheraHub.Application.Abstractions.Results;

namespace TheraHub.Application.Practices;

public class RenamePracticeCommandHandler(IApplicationDbContext db)
    : ICommandHandler<RenamePracticeCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(
        RenamePracticeCommand command,
        CancellationToken cancellationToken = default)
    {
        // The "Tenant" query filter leaves only the current user's practice.
        var practice = await db.Practices.FirstOrDefaultAsync(cancellationToken);

        if (practice is null)
            return Error.NotFound("practice.not-found", "No se encontró el consultorio.");

        practice.Rename(command.Name.Trim());

        return await db.SaveAsync(cancellationToken);
    }
}
