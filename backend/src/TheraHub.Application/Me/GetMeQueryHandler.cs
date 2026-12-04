using Microsoft.EntityFrameworkCore;
using TheraHub.Application.Abstractions.Authentication;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Abstractions.Persistence;
using TheraHub.Application.Abstractions.Results;

namespace TheraHub.Application.Me;

public class GetMeQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IQueryHandler<GetMeQuery, MeResponse>
{
    public async Task<Result<MeResponse>> HandleAsync(GetMeQuery query, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserName is null)
            return Error.Forbidden("auth.required", "Debes iniciar sesión.");

        // The "Tenant" query filter leaves only the current user's practice.
        var practice = await db.Practices
            .AsNoTracking()
            .Select(p => new { p.PublicId, p.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (practice is null)
            return Error.NotFound("practice.not-found", "No se encontró el consultorio.");

        Guid? psychologistPublicId = null;
        if (currentUser.PsychologistId is { } psychologistId)
        {
            psychologistPublicId = await db.Psychologists
                .AsNoTracking()
                .Where(p => p.Id == psychologistId)
                .Select(p => (Guid?)p.PublicId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return Result<MeResponse>.Success(new MeResponse(
            currentUser.UserName,
            practice.PublicId,
            practice.Name,
            psychologistPublicId));
    }
}
