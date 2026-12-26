using WorkflowSlaEngine.Domain.Entities;

namespace WorkflowSlaEngine.Application.Abstractions;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(ApplicationUser user, IEnumerable<string> roles);
    string CreateRefreshToken();
    string HashToken(string token);
}
