namespace WorkflowSlaEngine.Domain.Enums;

public enum AuditAction
{
    UserLoggedIn = 0,
    UserLoggedOut = 1,
    TokenRefreshed = 2,
    TemplateCreated = 10,
    TemplateUpdated = 11,
    TemplateDeactivated = 12,
    RequestCreated = 20,
    RequestSubmitted = 21,
    RequestResubmitted = 22,
    RequestCancelled = 23,
    StageApproved = 30,
    StageChangesRequested = 31,
    StageRejected = 32,
    SlaApproaching = 40,
    SlaBreached = 41,
    StageEscalated = 42
}
