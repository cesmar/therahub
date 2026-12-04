using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TheraHub.Infrastructure.Persistence;

namespace TheraHub.Infrastructure.Development;

public static class DevUserLoader
{
    public const string ConfigKey = "DevUser:UserName";

    /// <summary>
    /// Loads the development user once: call it after <c>app.Build()</c> and before <c>app.Run()</c>.
    /// Fails with a clear message when the setting is missing or the user does not exist.
    /// </summary>
    public static async Task LoadDevUserAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var userName = configuration[ConfigKey];
        if (string.IsNullOrWhiteSpace(userName))
            throw new InvalidOperationException(
                $"Falta la configuración '{ConfigKey}' en appsettings.Development.json (por ejemplo \"psicologa.dev\").");

        // Dedicated scope: the request pipeline has not started and there is no user yet.
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TheraHubDbContext>();

        // Only the "Tenant" filter is ignored: this lookup happens before any practice is known.
        // The "SoftDelete" filter stays active, so deleted rows are not found.
        var user = await db.AppUsers
            .IgnoreQueryFilters(["Tenant"])
            .AsNoTracking()
            .Where(u => u.UserName == userName && u.IsActive)
            .Select(u => new { u.Id, u.UserName, u.PracticeId })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
            throw new InvalidOperationException(
                $"El usuario de desarrollo '{userName}' ('{ConfigKey}') no existe o está inactivo en la base de datos.");

        var psychologistId = await db.Psychologists
            .IgnoreQueryFilters(["Tenant"])
            .AsNoTracking()
            .Where(p => p.AppUserId == user.Id && p.IsActive)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        services.GetRequiredService<DevUserContext>()
            .Initialize(user.Id, user.UserName, user.PracticeId, psychologistId);
    }
}
