using TheraHub.Domain.Common;

namespace TheraHub.Domain.Entities;

public class Psychologist : BaseAuditableEntity, ITenantEntity
{
    public int Id { get; private set; }
    public Guid PublicId { get; private set; }
    public int PracticeId { get; private set; }
    public int AppUserId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string? LicenseNumber { get; private set; }
    public bool IsActive { get; private set; }

    public Psychologist(int practiceId, int appUserId, string firstName, string lastName, string? licenseNumber)
    {
        PracticeId = practiceId;
        AppUserId = appUserId;
        FirstName = firstName;
        LastName = lastName;
        LicenseNumber = licenseNumber;
        IsActive = true;
    }
}
