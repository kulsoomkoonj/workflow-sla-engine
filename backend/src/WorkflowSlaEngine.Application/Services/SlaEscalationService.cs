using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Mapping;
using WorkflowSlaEngine.Application.Options;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Workflow;

namespace WorkflowSlaEngine.Application.Services;

public sealed class SlaEscalationService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;
    private readonly IWorkflowNotifier _notifier;
    private readonly SlaMonitorOptions _options;
    private readonly ILogger<SlaEscalationService> _logger;

    public SlaEscalationService(
        IAppDbContext db,
        IClock clock,
        IAuditLogger audit,
        IWorkflowNotifier notifier,
        IOptions<SlaMonitorOptions> options,
        ILogger<SlaEscalationService> logger)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
        _notifier = notifier;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> ScanAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var stages = await _db.RequestStages
            .Include(s => s.Request).ThenInclude(r => r.Template)
            .Include(s => s.Request).ThenInclude(r => r.Requester)
            .Include(s => s.Request).ThenInclude(r => r.Stages)
            .Where(s => s.Request.Status == RequestStatus.InProgress
                        && (s.Status == StageStatus.Active || s.Status == StageStatus.Escalated)
                        && s.DueAt != null)
            .ToListAsync(cancellationToken);

        var actions = 0;
        foreach (var stage in stages)
        {
            if (await TryWarnAsync(stage, now, cancellationToken))
            {
                actions++;
            }

            if (await TryEscalateAsync(stage, now, cancellationToken))
            {
                actions++;
            }
        }

        if (actions > 0)
        {
            _logger.LogInformation("SLA monitor applied {ActionCount} warning or escalation actions.", actions);
        }

        return actions;
    }

    private async Task<bool> TryWarnAsync(RequestStage stage, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (stage.SlaWarningSent || stage.SlaBreached || stage.DueAt is null || now >= stage.DueAt)
        {
            return false;
        }

        var window = SlaCalculator.WarningWindow(stage.SlaHours, _options.WarningThresholdRatio, _options.MinimumWarningMinutes);
        if (stage.DueAt.Value - now > window)
        {
            return false;
        }

        stage.SlaWarningSent = true;
        stage.ConcurrencyStamp = Guid.NewGuid();
        stage.Request.UpdatedAt = now;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.SlaApproaching,
            nameof(RequestStage),
            stage.Id,
            $"SLA approaching for {stage.Request.RequestNumber} stage '{stage.Name}'.",
            new { stage.Request.RequestNumber, stage.Name, stage.DueAt },
            actorDisplayName: "sla-monitor",
            cancellationToken: cancellationToken);

        await _notifier.SlaAlertAsync(new SlaAlertDto(
            stage.RequestId,
            stage.Request.RequestNumber,
            stage.Request.Title,
            stage.Id,
            stage.Name,
            SlaAlertKind.Approaching,
            stage.DueAt,
            now,
            $"SLA for '{stage.Name}' on {stage.Request.RequestNumber} is approaching."), cancellationToken);

        return true;
    }

    private async Task<bool> TryEscalateAsync(RequestStage stage, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (stage.DueAt is null || now < stage.DueAt)
        {
            return false;
        }

        if (stage.SlaBreached && stage.Status == StageStatus.Escalated)
        {
            return false;
        }

        stage.SlaBreached = true;
        stage.SlaWarningSent = true;
        stage.Status = StageStatus.Escalated;
        stage.EscalatedAt ??= now;
        stage.EscalationCount += 1;
        stage.ConcurrencyStamp = Guid.NewGuid();
        stage.Request.UpdatedAt = now;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.SlaBreached,
            nameof(RequestStage),
            stage.Id,
            $"SLA breached for {stage.Request.RequestNumber} stage '{stage.Name}'.",
            new { stage.Request.RequestNumber, stage.Name, stage.DueAt },
            actorDisplayName: "sla-monitor",
            cancellationToken: cancellationToken);

        await _audit.WriteAsync(
            AuditAction.StageEscalated,
            nameof(RequestStage),
            stage.Id,
            $"Escalated {stage.Request.RequestNumber} stage '{stage.Name}' after SLA breach.",
            new { stage.Request.RequestNumber, stage.Name, stage.EscalationCount },
            actorDisplayName: "sla-monitor",
            cancellationToken: cancellationToken);

        var alert = new SlaAlertDto(
            stage.RequestId,
            stage.Request.RequestNumber,
            stage.Request.Title,
            stage.Id,
            stage.Name,
            SlaAlertKind.Escalated,
            stage.DueAt,
            now,
            $"SLA breached for '{stage.Name}' on {stage.Request.RequestNumber}. Stage escalated.");

        await _notifier.SlaAlertAsync(alert, cancellationToken);
        await _notifier.InboxChangedAsync(cancellationToken);

        var detail = stage.Request.ToDetail(new SystemUser(), now);
        await _notifier.RequestUpdatedAsync(detail, cancellationToken);
        return true;
    }

    private sealed class SystemUser : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid UserId => Guid.Empty;
        public string DisplayName => "sla-monitor";
        public string UserName => "sla-monitor";
        public IReadOnlyCollection<string> Roles { get; } = [Domain.Constants.AppRoles.Admin];
        public bool IsInRole(string role) => true;
    }
}
