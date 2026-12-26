using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Domain.Entities;

public class WorkflowRequest
{
    public Guid Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public Guid TemplateId { get; set; }
    public Guid RequesterId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string BusinessJustification { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;
    public decimal? Amount { get; set; }
    public string? CostCenter { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    public int CurrentStageOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public WorkflowTemplate Template { get; set; } = null!;
    public ApplicationUser Requester { get; set; } = null!;
    public ICollection<RequestStage> Stages { get; set; } = new List<RequestStage>();
}
