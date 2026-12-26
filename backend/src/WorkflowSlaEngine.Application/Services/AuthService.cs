using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Options;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace WorkflowSlaEngine.Application.Services;

public sealed class AuthService
{
    private readonly IIdentityGateway _identity;
    private readonly ITokenService _tokens;
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;
    private readonly JwtOptions _jwt;

    public AuthService(
        IIdentityGateway identity,
        ITokenService tokens,
        IAppDbContext db,
        IClock clock,
        IAuditLogger audit,
        IOptions<JwtOptions> jwt)
    {
        _identity = identity;
        _tokens = tokens;
        _db = db;
        _clock = clock;
        _audit = audit;
        _jwt = jwt.Value;
    }

    public async Task<(AuthResponse Response, string RefreshToken)> LoginAsync(
        LoginRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var user = await _identity.FindByUserNameAsync(request.UserName.Trim(), cancellationToken);
        if (user is null || !user.IsActive || !await _identity.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedException("Invalid username or password.");
        }

        var roles = await _identity.GetRolesAsync(user);
        var (access, expires) = _tokens.CreateAccessToken(user, roles);
        var refresh = await IssueRefreshTokenAsync(user.Id, ip, cancellationToken);

        await _audit.WriteAsync(
            AuditAction.UserLoggedIn,
            nameof(ApplicationUser),
            user.Id,
            $"{user.DisplayName} signed in.",
            actorUserId: user.Id,
            actorDisplayName: user.DisplayName,
            cancellationToken: cancellationToken);

        return (new AuthResponse(access, expires, ToProfile(user, roles)), refresh);
    }

    public async Task<(AuthResponse Response, string RefreshToken)> RefreshAsync(
        string refreshToken,
        string? ip,
        CancellationToken cancellationToken)
    {
        var hash = _tokens.HashToken(refreshToken);
        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.RevokedAt is not null || stored.ExpiresAt <= _clock.UtcNow || !stored.User.IsActive)
        {
            throw new UnauthorizedException("Refresh token is invalid or expired.");
        }

        stored.RevokedAt = _clock.UtcNow;
        var roles = await _identity.GetRolesAsync(stored.User);
        var (access, expires) = _tokens.CreateAccessToken(stored.User, roles);
        var next = await IssueRefreshTokenAsync(stored.UserId, ip, cancellationToken, stored);

        await _audit.WriteAsync(
            AuditAction.TokenRefreshed,
            nameof(ApplicationUser),
            stored.UserId,
            $"{stored.User.DisplayName} rotated a refresh token.",
            actorUserId: stored.UserId,
            actorDisplayName: stored.User.DisplayName,
            cancellationToken: cancellationToken);

        return (new AuthResponse(access, expires, ToProfile(stored.User, roles)), next);
    }

    public async Task LogoutAsync(string? refreshToken, Guid? userId, string? displayName, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = _tokens.HashToken(refreshToken);
            var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
            if (stored is not null && stored.RevokedAt is null)
            {
                stored.RevokedAt = _clock.UtcNow;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        if (userId is not null)
        {
            await _audit.WriteAsync(
                AuditAction.UserLoggedOut,
                nameof(ApplicationUser),
                userId,
                $"{displayName ?? "User"} signed out.",
                actorUserId: userId,
                actorDisplayName: displayName,
                cancellationToken: cancellationToken);
        }
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _identity.FindByIdAsync(userId, cancellationToken)
                   ?? throw new NotFoundException("User was not found.");
        var roles = await _identity.GetRolesAsync(user);
        return ToProfile(user, roles);
    }

    private async Task<string> IssueRefreshTokenAsync(
        Guid userId,
        string? ip,
        CancellationToken cancellationToken,
        RefreshToken? previous = null)
    {
        var raw = _tokens.CreateRefreshToken();
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = _tokens.HashToken(raw),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = _clock.UtcNow.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ip
        };

        _db.RefreshTokens.Add(entity);
        if (previous is not null)
        {
            previous.ReplacedByTokenId = entity.Id;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return raw;
    }

    private static UserProfileDto ToProfile(ApplicationUser user, IList<string> roles) =>
        new(user.Id, user.UserName ?? string.Empty, user.Email ?? string.Empty, user.DisplayName, roles.ToList());
}
