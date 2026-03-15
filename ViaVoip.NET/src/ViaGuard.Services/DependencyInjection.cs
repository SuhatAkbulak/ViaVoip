using Microsoft.Extensions.DependencyInjection;
using ViaGuard.Core.Interfaces;

namespace ViaGuard.Services;

/// <summary>
/// N-tier: Business Logic Layer (Services) DI kayıtları.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddViaGuardServices(this IServiceCollection services)
    {
        services.AddScoped<IProjectSettingsService, ProjectSettingsService>();
        services.AddScoped<IVirtualPBXService, VirtualPBXService>();

        // Mevcut servisler (singleton)
        services.AddSingleton<IMaskingService, MaskingService>();
        services.AddSingleton<IAssistanceOrchestrator, AssistanceOrchestrator>();

        return services;
    }
}
