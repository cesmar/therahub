using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TheraHub.Application.Abstractions.Authentication;

namespace TheraHub.Infrastructure.Services;

/// <summary>Reads the signed-in user from the JWT claims. Until #21 there are no claims, so it is anonymous.</summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    // ASP.NET Core's JwtBearerHandler remaps the "sub" claim to ClaimTypes.NameIdentifier by
    // default, so we check both to work regardless of how #21 configures MapInboundClaims.
    public int? AppUserId => ParseInt(
        Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Principal?.FindFirst("sub")?.Value);

    public string? UserName =>
        Principal?.FindFirst(ClaimTypes.Name)?.Value ?? Principal?.FindFirst("name")?.Value;

    public int? PracticeId => ParseInt(Principal?.FindFirst("practiceId")?.Value);

    public int? PsychologistId => ParseInt(Principal?.FindFirst("psychologistId")?.Value);

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    private static int? ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;
}
