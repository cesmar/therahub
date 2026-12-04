using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TheraHub.Application.Abstractions.Authentication;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Abstractions.Persistence;
using TheraHub.Application.Abstractions.Tenancy;
using TheraHub.Infrastructure.Development;
using TheraHub.Infrastructure.Mediator;
using TheraHub.Infrastructure.Persistence;
using TheraHub.Infrastructure.Persistence.Interceptors;
using TheraHub.Infrastructure.Services;

namespace TheraHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddScoped<ISender, Sender>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentTenant, CurrentTenant>();

        // The development user exists only in Development; every other environment reads the claims.
        // The DevUserContext singleton is filled once after Build() by LoadDevUserAsync.
        if (environment.IsDevelopment())
        {
            services.AddSingleton<DevUserContext>();
            services.AddScoped<ICurrentUser, DevCurrentUser>();
        }
        else
        {
            services.AddScoped<ICurrentUser, CurrentUser>();
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();

        services.AddDbContext<TheraHubDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<TheraHubDbContext>());

        return services;
    }
}
