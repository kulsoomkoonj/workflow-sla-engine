namespace WorkflowSlaEngine.Domain.Enums;

public enum StageStatus
{
    Pending = 0,
    Active = 1,
    Approved = 2,
    ChangesRequested = 3,
    Rejected = 4,
    Escalated = 5,
    Skipped = 6
}
