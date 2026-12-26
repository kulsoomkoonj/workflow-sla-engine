using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Options;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Infrastructure.Auditing;
using WorkflowSlaEngine.Infrastructure.Auth;
using WorkflowSlaEngine.Infrastructure.Background;
using WorkflowSlaEngine.Infrastructure.Identity;
using WorkflowSlaEngine.Infrastructure.Persistence;
using WorkflowSlaEngine.Infrastructure.Seeding;
using WorkflowSlaEngine.Infrastructure.Time;

namespace WorkflowSlaEngine.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? configuration["CONNECTION_STRING"]
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SlaMonitorOptions>(configuration.GetSection(SlaMonitorOptions.SectionName));

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 8;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");
        }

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
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole(AppRoles.Admin));
            options.AddPolicy("ApproverOrAdmin", policy => policy.RequireRole(AppRoles.Approver, AppRoles.Admin));
            options.AddPolicy("RequesterOrAdmin", policy => policy.RequireRole(AppRoles.Requester, AppRoles.Admin));
        });

        services.AddHttpContextAccessor();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IIdentityGateway, IdentityGateway>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<DatabaseSeeder>();
        var slaEnabled = configuration.GetValue("SlaMonitor:Enabled", true);
        if (slaEnabled)
        {
            services.AddHostedService<SlaMonitorBackgroundService>();
        }

        return services;
    }
}
