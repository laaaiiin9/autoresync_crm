using System.Text;
using AutoResync.api.Authorization;
using AutoResync.api.Configuration;
using AutoResync.api.Interfaces.Auth;
using AutoResync.api.Interfaces.Platform;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.api.Middleware;
using AutoResync.api.Repositories.Authentication;
using AutoResync.api.Repositories.PlatformUsers;
using AutoResync.api.Repositories.Tenants;
using AutoResync.api.Services.Auth;
using AutoResync.api.Services.BusinessIntelligence;
using AutoResync.api.Services.Notifications;
using AutoResync.api.Services.Platform;
using AutoResync.api.Services.Tenant;
using AutoResync.infrastructure.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace AutoResync.api.Extensions;

/// <summary>
/// Central DI registration for the API and Application layer.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IPlatformUserRepository, PlatformUserRepository>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITenantManagementService, TenantManagementService>();
        services.AddScoped<IInstallationService, InstallationService>();
        services.AddScoped<IPlatformAdminService, PlatformAdminService>();

        // Phase 7: Automotive Repair Operational Services
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IInquiryService, InquiryService>();
        services.AddScoped<IRepairJobService, RepairJobService>();
        services.AddScoped<IEquipmentService, EquipmentService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<ILoyaltyService, LoyaltyService>();
        services.AddScoped<IRetentionService, RetentionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<ISyncService, SyncService>();

        // Phase 9: Business Intelligence & Reporting
        services.AddScoped<IKpiService, KpiService>();
        services.AddScoped<IChartService, ChartService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IRoleDashboardService, RoleDashboardService>();
        services.AddScoped<ISimpleRetentionService, SimpleRetentionService>();

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var fieldErrors = context.ModelState
                        .Where(kvp => kvp.Value != null && kvp.Value.Errors.Count > 0)
                        .ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value!.Errors
                                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                                .ToArray());

                    var problem = new ProblemDetails
                    {
                        Type = "https://autoresync.local/errors/validation-error",
                        Title = "Please review the highlighted fields",
                        Status = StatusCodes.Status422UnprocessableEntity,
                        Detail = "One or more fields contain invalid values. Please check your input and try again.",
                        Instance = context.HttpContext.Request.Path
                    };
                    problem.Extensions["errorCode"] = "VALIDATION_ERROR";
                    problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                    problem.Extensions["errors"] = fieldErrors;

                    return new ObjectResult(problem)
                    {
                        StatusCode = StatusCodes.Status422UnprocessableEntity,
                        ContentTypes = { "application/problem+json" }
                    };
                };
            });
        services.AddOpenApi();

        // Register Infrastructure dependencies through a single composition root.
        services.AddInfrastructureServices(configuration);

        return services;
    }
}
