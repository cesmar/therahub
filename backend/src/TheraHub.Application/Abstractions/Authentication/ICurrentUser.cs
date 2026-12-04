namespace TheraHub.Application.Abstractions.Authentication;

/// <summary>The signed-in user. Never throws: when there is no user every value is null/false.</summary>
public interface ICurrentUser
{
    int? AppUserId { get; }
    string? UserName { get; }
    int? PracticeId { get; }
    int? PsychologistId { get; }
    bool IsAuthenticated { get; }
}
