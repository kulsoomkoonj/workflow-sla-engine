using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Application.Contracts;

public sealed record CreateRequestDto(
    Guid TemplateId,
    string Title,
    string Description,
    string BusinessJustification,
    RequestPriority Priority,
    decimal? Amount,
    string? CostCenter,
    bool SubmitImmediately);

public sealed record UpdateDraftRequestDto(
    string Title,
    string Description,
    string BusinessJustification,
    RequestPriority Priority,
    decimal? Amount,
    string? CostCenter);

public sealed record StageActionRequest(
    Guid ConcurrencyStamp,
    string? Rationale);

public sealed record RequestStageDto(
    Guid Id,
    int SortOrder,
    string Name,
    string Instructions,
    string RequiredRole,
    int SlaHours,
    StageStatus Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? CompletedAt,
    string? DecisionByDisplayName,
    StageDecision? Decision,
    string? DecisionRationale,
    bool SlaWarningSent,
    bool SlaBreached,
    DateTimeOffset? EscalatedAt,
    int EscalationCount,
    Guid ConcurrencyStamp,
    double? RemainingHours,
    string SlaState);

public sealed record RequestListItemDto(
    Guid Id,
    string RequestNumber,
    string Title,
    string TemplateName,
    string Category,
    RequestStatus Status,
    RequestPriority Priority,
    string RequesterDisplayName,
    string? CurrentStageName,
    string? CurrentStageRole,
    DateTimeOffset? CurrentStageDueAt,
    string? CurrentSlaState,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record RequestDetailDto(
    Guid Id,
    string RequestNumber,
    Guid TemplateId,
    string TemplateName,
    string Category,
    Guid RequesterId,
    string RequesterDisplayName,
    string Title,
    string Description,
    string BusinessJustification,
    RequestPriority Priority,
    decimal? Amount,
    string? CostCenter,
    RequestStatus Status,
    int CurrentStageOrder,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? CompletedAt,
    Guid ConcurrencyStamp,
    IReadOnlyList<RequestStageDto> Stages,
    bool CanActOnCurrentStage,
    bool CanEdit,
    bool CanCancel);

public sealed record InboxItemDto(
    Guid RequestId,
    string RequestNumber,
    string Title,
    string TemplateName,
    RequestPriority Priority,
    string RequesterDisplayName,
    Guid StageId,
    string StageName,
    string RequiredRole,
    StageStatus StageStatus,
    DateTimeOffset? DueAt,
    string SlaState,
    Guid ConcurrencyStamp,
    DateTimeOffset SubmittedAt);

public sealed record SlaAlertDto(
    Guid RequestId,
    string RequestNumber,
    string Title,
    Guid StageId,
    string StageName,
    SlaAlertKind Kind,
    DateTimeOffset? DueAt,
    DateTimeOffset OccurredAt,
    string Message);
