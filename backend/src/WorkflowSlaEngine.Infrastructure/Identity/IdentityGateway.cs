using Microsoft.AspNetCore.Identity;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Domain.Entities;

namespace WorkflowSlaEngine.Infrastructure.Identity;

public sealed class IdentityGateway : IIdentityGateway
{
    private readonly UserManager<ApplicationUser> _users;

    public IdentityGateway(UserManager<ApplicationUser> users)
    {
        _users = users;
    }

    public Task<ApplicationUser?> FindByUserNameAsync(string userName, CancellationToken cancellationToken = default) =>
        _users.FindByNameAsync(userName);

    public Task<ApplicationUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _users.FindByIdAsync(id.ToString());

    public Task<bool> CheckPasswordAsync(ApplicationUser user, string password) =>
        _users.CheckPasswordAsync(user, password);

    public Task<IList<string>> GetRolesAsync(ApplicationUser user) =>
        _users.GetRolesAsync(user);
}
