using System.Text.Json;
using Microsoft.AspNetCore.Http;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Infrastructure.Persistence;

namespace WorkflowSlaEngine.Infrastructure.Auditing;

public sealed class AuditLogger : IAuditLogger
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _http;

    public AuditLogger(AppDbContext db, ICurrentUser user, IClock clock, IHttpContextAccessor http)
    {
        _db = db;
        _user = user;
        _clock = clock;
        _http = http;
    }

    public async Task WriteAsync(
        AuditAction action,
        string entityType,
        Guid? entityId,
        string summary,
        object? details = null,
        Guid? actorUserId = null,
        string? actorDisplayName = null,
        CancellationToken cancellationToken = default)
    {
        var actorId = actorUserId ?? (_user.IsAuthenticated ? _user.UserId : null);
        var actorName = actorDisplayName
                        ?? (_user.IsAuthenticated ? _user.DisplayName : "system");

        _db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            OccurredAt = _clock.UtcNow,
            ActorUserId = actorId == Guid.Empty ? null : actorId,
            ActorDisplayName = actorName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary,
            DetailsJson = details is null ? "{}" : JsonSerializer.Serialize(details),
            CorrelationId = _http.HttpContext?.TraceIdentifier
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
