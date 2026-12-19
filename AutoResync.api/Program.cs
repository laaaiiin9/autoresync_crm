using AutoResync.api.Extensions;
using AutoResync.api.Middleware;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Platform.Seeders;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using AutoResync.infrastructure.Persistence.Tenant.Seeders;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    try
    {
        var platformDb = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await platformDb.Database.MigrateAsync();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await PlatformSeeder.SeedAsync(platformDb, passwordHasher);
    }
    catch (Exception ex)
    {
        logger.LogWarning("Skipped platform migration/seeding on startup: {Message}", ex.Message);
    }
}

if (args.Contains("--seed-demo", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var platformDb = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
    var resolver = scope.ServiceProvider.GetRequiredService<ITenantConnectionResolver>();
    var tenants = await platformDb.Tenants.AsNoTracking().Where(t => !t.IsDeleted).ToListAsync();

    foreach (var t in tenants)
    {
        try
        {
            var latestSub = await platformDb.Subscriptions
                .Include(s => s.SubscriptionPlan)
                .AsNoTracking()
                .Where(s => s.TenantId == t.Id && !s.IsDeleted)
                .OrderByDescending(s => s.EndDate)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync();
            var maxBranches = latestSub?.SubscriptionPlan?.MaxBranches > 0
                ? latestSub.SubscriptionPlan.MaxBranches
                : 1;

            var connStr = await resolver.GetConnectionStringAsync(t.Id);
            var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connStr).Options;
            using var tenantDb = new TenantDbContext(options);
            var seeded = await TenantDemoDataSeeder.SeedMainTransactionsAsync(tenantDb, 250, default, maxBranches);
            Console.WriteLine($"[SeedDemo] Tenant {t.Id} ({t.CompanyName}): seeded {seeded} main transaction(s).");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SeedDemo] Tenant {t.Id} ({t.CompanyName}) failed: {ex.Message}");
        }
    }
    return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/api/health", () => Results.Ok(new
{
    service = "AutoResync.api",
    status = "Healthy",
    timestampUtc = DateTime.UtcNow
}));

app.Run();
