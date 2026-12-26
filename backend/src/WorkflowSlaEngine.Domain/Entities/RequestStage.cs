using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Domain.Entities;

public class RequestStage
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid? StageDefinitionId { get; set; }
    public int SortOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public string RequiredRole { get; set; } = string.Empty;
    public int SlaHours { get; set; }
    public StageStatus Status { get; set; } = StageStatus.Pending;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid? DecisionByUserId { get; set; }
    public string? DecisionByDisplayName { get; set; }
    public StageDecision? Decision { get; set; }
    public string? DecisionRationale { get; set; }
    public bool SlaWarningSent { get; set; }
    public bool SlaBreached { get; set; }
    public DateTimeOffset? EscalatedAt { get; set; }
    public int EscalationCount { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public WorkflowRequest Request { get; set; } = null!;
}
