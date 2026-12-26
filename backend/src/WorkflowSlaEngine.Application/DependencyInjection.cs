using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using WorkflowSlaEngine.Application.Services;

namespace WorkflowSlaEngine.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<Validation.LoginRequestValidator>();
        services.AddScoped<AuthService>();
        services.AddScoped<TemplateService>();
        services.AddScoped<RequestService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<AuditQueryService>();
        services.AddScoped<SlaEscalationService>();
        return services;
    }
}
