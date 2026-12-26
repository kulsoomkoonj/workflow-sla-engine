using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Domain.Entities;

public class AuditEvent
{
    public Guid Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorUserId { get; set; }
    public string ActorDisplayName { get; set; } = "system";
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string DetailsJson { get; set; } = "{}";
    public string? CorrelationId { get; set; }
}
