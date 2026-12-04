using TheraHub.Application.Abstractions.Authentication;
using TheraHub.Application.Abstractions.Tenancy;

namespace TheraHub.Infrastructure.Services;

public class CurrentTenant : ICurrentTenant
{
    // No practice has this id, so tenant-filtered queries return nothing when there is no user.
    public const int NoTenant = -1;

    private readonly ICurrentUser _currentUser;

    public CurrentTenant(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    public int PracticeId => _currentUser.PracticeId ?? NoTenant;
}
