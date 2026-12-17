using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Identity.AccountDirectory;
using AutoResync.infrastructure.Identity.PasswordHashing;
using AutoResync.infrastructure.Identity.TenantResolution;
using AutoResync.infrastructure.Identity.TokenManagement;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using AutoResync.infrastructure.Services.Authentication;
using AutoResync.infrastructure.Services.Platform;
using AutoResync.infrastructure.Services.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AutoResync.infrastructure.DependencyInjection;

/// <summary>
/// Registers all Infrastructure services (DbContexts, repositories, identity,
/// tenant provisioning, and synchronization) with the DI container.
/// </summary>
public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var platformConnection = configuration.GetConnectionString("PlatformConnection");
        var tenantTemplateConnection = configuration.GetConnectionString("TenantTemplateConnection");
        var localConnection = configuration.GetConnectionString("LocalConnection");

        services.AddDbContext<PlatformDbContext>(options =>
            options.UseSqlServer(platformConnection, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Platform")));

        // Dynamically resolves the authenticated tenant's database connection per request.
        services.AddDbContext<TenantDbContext>((serviceProvider, options) =>
        {
            var tenantContext = serviceProvider.GetService<ITenantContext>();
            var connectionString = !string.IsNullOrWhiteSpace(tenantContext?.TenantConnectionString)
                ? tenantContext.TenantConnectionString
                : tenantTemplateConnection;

            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"));
        });

        services.AddDbContext<LocalDbContext>(options =>
            options.UseSqlServer(localConnection, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Local")));

        // Phase 3: Identity, Security, Account Directory, Tenant Resolution, and Offline Auth
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<ITenantConnectionResolver, TenantConnectionResolver>();
        services.AddScoped<IAccountDirectoryService, AccountDirectoryService>();
        services.AddScoped<IOfflineAuthService, OfflineAuthService>();

        // Phase 4: Tenant Database Provisioning & Migrations
        services.AddScoped<ITenantMigrationService, TenantMigrationService>();
        services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();

        return services;
    }
}
