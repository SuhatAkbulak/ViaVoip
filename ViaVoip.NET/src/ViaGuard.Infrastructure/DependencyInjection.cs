using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ViaGuard.Core.Interfaces;
using ViaGuard.Infrastructure.Clients;
using ViaGuard.Infrastructure.Data;
using ViaGuard.Infrastructure.Data.Repositories;
using ViaGuard.Infrastructure.Handlers;
using ViaGuard.Infrastructure.Servers;

namespace ViaGuard.Infrastructure;

/// <summary>
/// N-tier: Data Access / Infrastructure Layer DI kayıtları.
/// DbContext, Repository'ler, Weaviate, BiGaraj, CallSessionManager, AGI.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddViaGuardInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ViaGuardDbContext>(o =>
        {
            o.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly("ViaGuard.Infrastructure"));
            o.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IProjectSettingsRepository, ProjectSettingsRepository>();
        services.AddScoped<IVirtualPBXRepository, VirtualPBXRepository>();
        services.AddScoped<IPlannedCallRepository, PlannedCallRepository>();
        services.AddScoped<IWeaviateConnectionRepository, WeaviateConnectionRepository>();

        // HttpClient (Weaviate) API projesinde kaydedilir; Infrastructure Http paketi gerektirmez
        services.AddSingleton<IBiGarajClient, BiGarajClient>();
        services.AddSingleton<ICallSessionManager, CallSessionManager>();
        services.AddScoped<IAsteriskAriClient, AsteriskAriClient>();
        services.AddScoped<IAsteriskAjamClient, AsteriskAjamClient>();

        // AGI (Remote FastAGI): agi-name → handler routing
        services.AddSingleton<IRecentAgiConnectionStore, RecentAgiConnectionStore>();
        services.AddSingleton<IAgiHandler, DefaultAgiHandler>();
        services.AddSingleton<AgiHandlerRegistry>(sp =>
            new AgiHandlerRegistry(sp.GetServices<IAgiHandler>()));
        services.AddHostedService<AgiServer>();

        return services;
    }
}
