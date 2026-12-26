using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Mapping;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Workflow;

namespace WorkflowSlaEngine.Application.Services;

public sealed class DashboardService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public DashboardService(IAppDbContext db, ICurrentUser user, IClock clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    public async Task<DashboardMetricsDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var since = now.AddDays(-30);

        var requestsQuery = _db.Requests
            .Include(r => r.Template)
            .Include(r => r.Requester)
            .Include(r => r.Stages)
            .AsQueryable();

        if (!_user.IsInRole(AppRoles.Admin) && !_user.IsInRole(AppRoles.Approver))
        {
            requestsQuery = requestsQuery.Where(r => r.RequesterId == _user.UserId);
        }

        var requests = await requestsQuery.ToListAsync(cancellationToken);
        var stages = requests.SelectMany(r => r.Stages).ToList();

        var active = requests.Count(r => r.Status is RequestStatus.InProgress or RequestStatus.ChangesRequested);
        var pendingApprovals = stages.Count(s => StageTransitions.IsActionable(s.Status));
        var overdue = stages.Count(s => s.Status == StageStatus.Escalated || (StageTransitions.IsActionable(s.Status) && s.DueAt <= now));
        var approaching = stages.Count(s =>
            StageTransitions.IsActionable(s.Status) && SlaCalculator.State(s, now) == "approaching");

        var completedStages = stages.Where(s => s.CompletedAt is not null && s.StartedAt is not null
            && s.Status is StageStatus.Approved or StageStatus.Rejected or StageStatus.ChangesRequested).ToList();
        var onTime = completedStages.Count(s => s.DueAt is null || s.CompletedAt <= s.DueAt || !s.SlaBreached);
        var compliance = completedStages.Count == 0 ? 100d : Math.Round(100d * onTime / completedStages.Count, 1);

        var closed = requests.Where(r => r.CompletedAt is not null && r.SubmittedAt is not null && r.CompletedAt >= since).ToList();
        var avgCycle = closed.Count == 0
            ? 0
            : Math.Round(closed.Average(r => (r.CompletedAt!.Value - r.SubmittedAt!.Value).TotalHours), 1);

        var byStatus = Enum.GetValues<RequestStatus>()
            .Select(status => new StatusCountDto(status, requests.Count(r => r.Status == status)))
            .ToList();

        var throughput = completedStages
            .GroupBy(s => s.Name)
            .Select(g => new StageThroughputDto(
                g.Key,
                g.Count(),
                Math.Round(g.Average(s => (s.CompletedAt!.Value - s.StartedAt!.Value).TotalHours), 1)))
            .OrderByDescending(x => x.CompletedCount)
            .Take(8)
            .ToList();

        var attention = requests
            .Where(r => r.Status == RequestStatus.InProgress)
            .Select(r => r.ToListItem(now))
            .Where(r => r.CurrentSlaState is "approaching" or "breached")
            .OrderBy(r => r.CurrentStageDueAt)
            .Take(8)
            .ToList();

        return new DashboardMetricsDto(
            active,
            pendingApprovals,
            overdue,
            approaching,
            compliance,
            requests.Count(r => r.Status == RequestStatus.Approved && r.CompletedAt >= since),
            requests.Count(r => r.Status == RequestStatus.Rejected && r.CompletedAt >= since),
            avgCycle,
            byStatus,
            throughput,
            attention);
    }
}
