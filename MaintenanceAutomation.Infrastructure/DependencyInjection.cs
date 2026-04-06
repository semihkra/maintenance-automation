using Hangfire;
using Hangfire.SqlServer;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Application.Interfaces.Services;
using MaintenanceAutomation.Infrastructure.Config;
using MaintenanceAutomation.Infrastructure.Features.Dashboard;
using MaintenanceAutomation.Infrastructure.Jobs;
using MaintenanceAutomation.Infrastructure.Messaging;
using MaintenanceAutomation.Infrastructure.Persistence;
using MaintenanceAutomation.Infrastructure.Persistence.Repositories;
using MaintenanceAutomation.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MaintenanceAutomation.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Mssql")
            ?? throw new InvalidOperationException("Connection string 'Mssql' not found.");

        services.AddHttpContextAccessor();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IMaintenanceRecordRepository, MaintenanceRecordRepository>();
        services.AddScoped<IServiceOrderRepository, ServiceOrderRepository>();
        services.AddScoped<INotificationLogRepository, NotificationLogRepository>();
        services.AddScoped<IAppUserRepository, AppUserRepository>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IEncryptionService, AesEncryptionService>();
        services.AddScoped<ICurrentCompanyProvider, CurrentCompanyProvider>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGeneratorService>();

        services.Configure<EmailSettings>(config.GetSection("EmailSettings"));

        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        services.AddSingleton<INotificationSender, RabbitMqEmailNotificationSender>();

        services.AddHostedService<RabbitMqStartupService>();

        services.AddHostedService<RabbitMqEmailConsumer>();

        services.AddScoped<
            MediatR.IRequestHandler<
                Application.Features.Dashboard.Queries.GetDashboardSummaryQuery,
                Application.DTOs.DashboardSummaryDto>,
            GetDashboardSummaryQueryHandler>();

        services.AddScoped<DailyMaintenanceScanJob>();

        services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout        = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout    = TimeSpan.FromMinutes(5),
                QueuePollInterval             = TimeSpan.Zero,
                UseRecommendedIsolationLevel  = true,
                DisableGlobalLocks            = true
            }));
        services.AddHangfireServer();

        return services;
    }
}
