using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using WorkflowSlaEngine.Application.Abstractions;

namespace WorkflowSlaEngine.Infrastructure.Auth;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }
    }

    public string DisplayName =>
        Principal?.FindFirstValue("display_name")
        ?? Principal?.FindFirstValue(ClaimTypes.Name)
        ?? "anonymous";

    public string UserName =>
        Principal?.FindFirstValue(ClaimTypes.Name)
        ?? Principal?.Identity?.Name
        ?? string.Empty;

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToArray()
        ?? [];

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;
}
