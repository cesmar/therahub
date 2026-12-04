namespace TheraHub.Application.Me;

public sealed record MeResponse(
    string UserName,
    Guid PracticePublicId,
    string PracticeName,
    Guid? PsychologistPublicId);
