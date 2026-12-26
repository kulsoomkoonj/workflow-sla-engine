namespace WorkflowSlaEngine.Domain.Enums;

public enum RequestStatus
{
    Draft = 0,
    InProgress = 1,
    ChangesRequested = 2,
    Approved = 3,
    Rejected = 4,
    Cancelled = 5
}
