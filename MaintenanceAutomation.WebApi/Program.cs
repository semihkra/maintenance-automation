using FluentValidation;
using Hangfire;
using MaintenanceAutomation.Application;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Infrastructure;
using MaintenanceAutomation.Infrastructure.Jobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Secret.json", optional: true, reloadOnChange: true);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddControllers().AddJsonOptions(opts =>
{
    opts.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

var jwtSettings = builder.Configuration.GetSection("Jwt");
var jwtSecret   = jwtSettings["Secret"] ?? "MaintenanceAutomationSuperSecretKey_CHANGEME";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtSettings["Issuer"] ?? "MaintenanceAutomation",
            ValidAudience            = jwtSettings["Audience"] ?? "MaintenanceAutomation",
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("AdminOnly", p =>
        p.RequireRole("Admin"));

    opts.AddPolicy("AdminOrShopOwner", p =>
        p.RequireRole("Admin", "ShopOwner"));

    opts.AddPolicy("FinanceAccess", p =>
        p.RequireRole("Admin", "ShopOwner"));

    opts.AddPolicy("TechnicianOrAdmin", p =>
        p.RequireRole("Admin", "Technician"));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title   = "Maintenance Automation API",
        Version = "v1",
        Description = "Bakım Şirketleri İçin Takip ve Finans Otomasyonu"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "JWT Token giriniz. Örnek: Bearer {token}"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Maintenance Automation v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        context.Response.ContentType = "application/json";
        
        bool isDbUpdateException = ex?.GetType().Name == "DbUpdateException";
        
        context.Response.StatusCode = ex switch
        {
            KeyNotFoundException => 404,
            FluentValidation.ValidationException => 400,
            UnauthorizedAccessException => 401,
            InvalidOperationException => 400,
            _ when isDbUpdateException => 400,
            _ => 500
        };
        var message = ex switch
        {
            FluentValidation.ValidationException ve =>
                ve.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }),
            _ when isDbUpdateException => 
                "İşlem başarısız oldu. Bu kayıt, sisteme bağlı diğer veriler (ör. servis formları, geçmiş kayıtlar vb.) içerdiği için silinemez. Lütfen silmek yerine pasif duruma almayı tercih ediniz.",
            _ => (object)(ex?.Message ?? "Internal server error")
        };
        await context.Response.WriteAsJsonAsync(new { errors = message });
    });
});

app.UseHangfireDashboard("/hangfire");

var scanHour = builder.Configuration.GetValue<int>("Notification:DailyScanHour", 9);
RecurringJob.AddOrUpdate<DailyMaintenanceScanJob>(
    "daily-maintenance-scan",
    job => job.ExecuteAsync(),
    $"0 {scanHour} * * *",
    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MaintenanceAutomation.Infrastructure.Persistence.AppDbContext>();
    
    try { await db.ApplyStartupDataFixesAsync(); }
    catch (Exception ex) { Log.Warning(ex, "Startup data fix failed (non-fatal)."); }

    try
    {
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        if (!db.AppUsers.Any(u => u.Email == "admin@maintenance.local"))
        {
            db.AppUsers.Add(new MaintenanceAutomation.Domain.Entities.AppUser
            {
                FullName     = "System Admin",
                Email        = "admin@maintenance.local",
                PasswordHash = hasher.Hash("Admin123!"),
                Role         = MaintenanceAutomation.Domain.Enums.UserRole.Admin,
                IsActive     = true
            });
            await db.SaveChangesAsync();
            Log.Information("Default admin user seeded: admin@maintenance.local");
        }

        if (!db.AppUsers.Any(u => u.Email == "shop@maintenance.local"))
        {
            db.AppUsers.Add(new MaintenanceAutomation.Domain.Entities.AppUser
            {
                FullName     = "Default Shop Owner",
                Email        = "shop@maintenance.local",
                PasswordHash = hasher.Hash("Shop123!"),
                Role         = MaintenanceAutomation.Domain.Enums.UserRole.ShopOwner,
                IsActive     = true
            });
            await db.SaveChangesAsync();
            Log.Information("Default shop owner seeded: shop@maintenance.local");
        }
    }
    catch (Exception ex) { Log.Warning(ex, "Admin seed failed (non-fatal)."); }
}

app.Run();
