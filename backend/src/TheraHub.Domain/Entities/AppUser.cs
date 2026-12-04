using TheraHub.Domain.Common;

namespace TheraHub.Domain.Entities;

public class AppUser : BaseAuditableEntity, ITenantEntity
{
    public int Id { get; private set; }
    public Guid PublicId { get; private set; }
    public int PracticeId { get; private set; }
    public string UserName { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public int AccessFailedCount { get; private set; }
    public DateTimeOffset? LockoutEndAt { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public bool IsActive { get; private set; }

    public AppUser(int practiceId, string userName, string email, string passwordHash)
    {
        PracticeId = practiceId;
        UserName = userName;
        Email = email;
        PasswordHash = passwordHash;
        IsActive = true;
    }
}
