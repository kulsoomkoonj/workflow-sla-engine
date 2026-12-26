using WorkflowSlaEngine.Domain.Entities;

namespace WorkflowSlaEngine.Application.Abstractions;

public interface IIdentityGateway
{
    Task<ApplicationUser?> FindByUserNameAsync(string userName, CancellationToken cancellationToken = default);
    Task<ApplicationUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> CheckPasswordAsync(ApplicationUser user, string password);
    Task<IList<string>> GetRolesAsync(ApplicationUser user);
}
