using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Application.Abstractions;

public interface IAuditLogger
{
    Task WriteAsync(
        AuditAction action,
        string entityType,
        Guid? entityId,
        string summary,
        object? details = null,
        Guid? actorUserId = null,
        string? actorDisplayName = null,
        CancellationToken cancellationToken = default);
}
