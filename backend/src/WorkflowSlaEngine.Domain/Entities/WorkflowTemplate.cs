namespace WorkflowSlaEngine.Domain.Entities;

public class WorkflowTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }

    public ICollection<WorkflowStageDefinition> Stages { get; set; } = new List<WorkflowStageDefinition>();
    public ICollection<WorkflowRequest> Requests { get; set; } = new List<WorkflowRequest>();
}
