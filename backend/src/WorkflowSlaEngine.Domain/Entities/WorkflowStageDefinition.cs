namespace WorkflowSlaEngine.Domain.Entities;

public class WorkflowStageDefinition
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public int SortOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public string RequiredRole { get; set; } = string.Empty;
    public int SlaHours { get; set; }

    public WorkflowTemplate Template { get; set; } = null!;
}
