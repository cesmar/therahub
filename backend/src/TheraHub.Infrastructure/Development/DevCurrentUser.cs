using TheraHub.Application.Abstractions.Authentication;

namespace TheraHub.Infrastructure.Development;

/// <summary>Current user for the Development environment only: always the user loaded at startup.</summary>
public sealed class DevCurrentUser : ICurrentUser
{
    private readonly DevUserContext _context;

    public DevCurrentUser(DevUserContext context)
    {
        _context = context;
    }

    public int? AppUserId => _context.IsLoaded ? _context.AppUserId : null;
    public string? UserName => _context.IsLoaded ? _context.UserName : null;
    public int? PracticeId => _context.IsLoaded ? _context.PracticeId : null;
    public int? PsychologistId => _context.IsLoaded ? _context.PsychologistId : null;
    public bool IsAuthenticated => _context.IsLoaded;
}
