namespace TheraHub.Infrastructure.Development;

/// <summary>
/// The development user, loaded ONCE at startup (see <see cref="DevUserLoader"/>) and then read-only.
/// It is a singleton and does not depend on the DbContext, so there is no DbContext ↔ current user cycle.
/// </summary>
public sealed class DevUserContext
{
    public bool IsLoaded { get; private set; }
    public int AppUserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public int PracticeId { get; private set; }
    public int? PsychologistId { get; private set; }

    public void Initialize(int appUserId, string userName, int practiceId, int? psychologistId)
    {
        if (IsLoaded)
            throw new InvalidOperationException("El usuario de desarrollo ya fue cargado.");

        AppUserId = appUserId;
        UserName = userName;
        PracticeId = practiceId;
        PsychologistId = psychologistId;
        IsLoaded = true;
    }
}
