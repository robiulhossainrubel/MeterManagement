using MeterManagement.Core.Interfaces;
using MeterManagement.Data;
using MeterManagement.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MeterManagement.Services;

/// <summary>
/// Extension methods for registering services with DI
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Register all MeterManagement services
    /// </summary>
    public static IServiceCollection AddMeterManagementServices(this IServiceCollection services)
    {
        // Repositories
        services.AddScoped<MeterRepository>();
        services.AddScoped<TokenRepository>();
        services.AddScoped<TariffRepository>();
        services.AddScoped<MeterKeyRepository>();
        services.AddScoped<UserRepository>();
        services.AddScoped<AuditLogRepository>();

        // Services
        services.AddScoped<IKeyManagementService, KeyManagementService>();
        services.AddScoped<ITokenService, TokenVendingService>();
        services.AddScoped<IMeterService, MeterRegistrationService>();
        services.AddScoped<TariffService>();
        services.AddScoped<AuditService>();

        return services;
    }
}
