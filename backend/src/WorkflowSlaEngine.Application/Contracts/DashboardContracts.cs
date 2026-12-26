using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Application.Contracts;

public sealed record DashboardMetricsDto(
    int ActiveRequests,
    int PendingApprovals,
    int OverdueEscalations,
    int ApproachingSla,
    double SlaComplianceRate,
    int ApprovedLast30Days,
    int RejectedLast30Days,
    double AverageCycleHours,
    IReadOnlyList<StatusCountDto> RequestsByStatus,
    IReadOnlyList<StageThroughputDto> StageThroughput,
    IReadOnlyList<RequestListItemDto> AttentionQueue);

public sealed record StatusCountDto(RequestStatus Status, int Count);

public sealed record StageThroughputDto(string StageName, int CompletedCount, double AverageHours);

public sealed record AuditEventDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid? ActorUserId,
    string ActorDisplayName,
    AuditAction Action,
    string EntityType,
    Guid? EntityId,
    string Summary,
    string DetailsJson);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
