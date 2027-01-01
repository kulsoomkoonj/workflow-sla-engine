using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Mapping;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;
using WorkflowSlaEngine.Domain.Workflow;

namespace WorkflowSlaEngine.Application.Services;

public sealed class RequestService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;
    private readonly IWorkflowNotifier _notifier;

    public RequestService(
        IAppDbContext db,
        ICurrentUser user,
        IClock clock,
        IAuditLogger audit,
        IWorkflowNotifier notifier)
    {
        _db = db;
        _user = user;
        _clock = clock;
        _audit = audit;
        _notifier = notifier;
    }

    public async Task<PagedResult<RequestListItemDto>> ListAsync(
        RequestStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = VisibleRequests();
        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.Title.ToLower().Contains(term)
                || r.RequestNumber.ToLower().Contains(term)
                || r.Template.Name.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        return new PagedResult<RequestListItemDto>(items.Select(r => r.ToListItem(now)).ToList(), total, page, pageSize);
    }

    public async Task<RequestDetailDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadVisibleAsync(id, cancellationToken);
        return request.ToDetail(_user, _clock.UtcNow);
    }

    public async Task<IReadOnlyList<InboxItemDto>> InboxAsync(CancellationToken cancellationToken)
    {
        if (!_user.IsInRole(AppRoles.Admin) && !_user.IsInRole(AppRoles.Approver))
        {
            throw new ForbiddenException("Only approvers can view the approval inbox.");
        }

        var now = _clock.UtcNow;
        var stages = await _db.RequestStages
            .Include(s => s.Request).ThenInclude(r => r.Template)
            .Include(s => s.Request).ThenInclude(r => r.Requester)
            .Where(s => s.Request.Status == RequestStatus.InProgress
                        && (s.Status == StageStatus.Active || s.Status == StageStatus.Escalated))
            .ToListAsync(cancellationToken);

        return stages
            .Where(s => _user.IsInRole(AppRoles.Admin) || _user.IsInRole(s.RequiredRole))
            .OrderBy(s => s.DueAt)
            .Select(s => new InboxItemDto(
                s.RequestId,
                s.Request.RequestNumber,
                s.Request.Title,
                s.Request.Template.Name,
                s.Request.Priority,
                s.Request.Requester.DisplayName,
                s.Id,
                s.Name,
                s.RequiredRole,
                s.Status,
                s.DueAt,
                SlaCalculator.State(s, now),
                s.ConcurrencyStamp,
                s.Request.SubmittedAt ?? s.Request.CreatedAt))
            .ToList();
    }

    public async Task<RequestDetailDto> CreateAsync(CreateRequestDto dto, CancellationToken cancellationToken)
    {
        if (!_user.IsInRole(AppRoles.Requester) && !_user.IsInRole(AppRoles.Admin))
        {
            throw new ForbiddenException("Only requesters can submit workflow requests.");
        }

        var template = await _db.Templates.Include(t => t.Stages)
            .FirstOrDefaultAsync(t => t.Id == dto.TemplateId && t.IsActive, cancellationToken)
            ?? throw new NotFoundException("Active workflow template was not found.");

        if (template.Stages.Count == 0)
        {
            throw new DomainException("The selected template has no approval stages.");
        }

        var now = _clock.UtcNow;
        var request = new WorkflowRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = await NextRequestNumberAsync(cancellationToken),
            TemplateId = template.Id,
            RequesterId = _user.UserId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            BusinessJustification = dto.BusinessJustification.Trim(),
            Priority = dto.Priority,
            Amount = dto.Amount,
            CostCenter = string.IsNullOrWhiteSpace(dto.CostCenter) ? null : dto.CostCenter.Trim(),
            Status = RequestStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            ConcurrencyStamp = Guid.NewGuid()
        };

        foreach (var definition in template.Stages.OrderBy(s => s.SortOrder))
        {
            request.Stages.Add(new RequestStage
            {
                Id = Guid.NewGuid(),
                RequestId = request.Id,
                StageDefinitionId = definition.Id,
                SortOrder = definition.SortOrder,
                Name = definition.Name,
                Instructions = definition.Instructions,
                RequiredRole = definition.RequiredRole,
                SlaHours = definition.SlaHours,
                Status = StageStatus.Pending,
                ConcurrencyStamp = Guid.NewGuid()
            });
        }

        _db.Requests.Add(request);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.RequestCreated,
            nameof(WorkflowRequest),
            request.Id,
            $"Created request {request.RequestNumber}.",
            new { request.RequestNumber, request.Title, Template = template.Name },
            cancellationToken: cancellationToken);

        if (dto.SubmitImmediately)
        {
            return await SubmitAsync(request.Id, cancellationToken);
        }

        return await GetAsync(request.Id, cancellationToken);
    }

    public async Task<RequestDetailDto> UpdateDraftAsync(Guid id, UpdateDraftRequestDto dto, CancellationToken cancellationToken)
    {
        var request = await LoadOwnedMutableAsync(id, cancellationToken);
        if (request.Status is not (RequestStatus.Draft or RequestStatus.ChangesRequested))
        {
            throw new DomainException("Only draft or returned requests can be edited.");
        }

        request.Title = dto.Title.Trim();
        request.Description = dto.Description.Trim();
        request.BusinessJustification = dto.BusinessJustification.Trim();
        request.Priority = dto.Priority;
        request.Amount = dto.Amount;
        request.CostCenter = string.IsNullOrWhiteSpace(dto.CostCenter) ? null : dto.CostCenter.Trim();
        request.UpdatedAt = _clock.UtcNow;
        request.ConcurrencyStamp = Guid.NewGuid();
        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<RequestDetailDto> SubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadOwnedMutableAsync(id, cancellationToken);
        if (request.Status != RequestStatus.Draft)
        {
            throw new DomainException("Only draft requests can be submitted.");
        }

        ActivateFirstStage(request);
        request.Status = RequestStatus.InProgress;
        request.SubmittedAt = _clock.UtcNow;
        request.UpdatedAt = _clock.UtcNow;
        request.ConcurrencyStamp = Guid.NewGuid();
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.RequestSubmitted,
            nameof(WorkflowRequest),
            request.Id,
            $"Submitted request {request.RequestNumber}.",
            new { request.RequestNumber, Stage = request.Stages.First(s => s.Status == StageStatus.Active).Name },
            cancellationToken: cancellationToken);

        var detail = await ReloadDetailAsync(request.Id, cancellationToken);
        await _notifier.RequestUpdatedAsync(detail, cancellationToken);
        await _notifier.InboxChangedAsync(cancellationToken);
        return detail;
    }

    public async Task<RequestDetailDto> ResubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadOwnedMutableAsync(id, cancellationToken);
        if (request.Status != RequestStatus.ChangesRequested)
        {
            throw new DomainException("Only returned requests can be resubmitted.");
        }

        var stage = request.Stages.FirstOrDefault(s => s.Status == StageStatus.ChangesRequested)
                    ?? throw new DomainException("No returned stage is available to resubmit.");

        var now = _clock.UtcNow;
        stage.Status = StageStatus.Active;
        stage.StartedAt = now;
        stage.DueAt = now.AddHours(stage.SlaHours);
        stage.CompletedAt = null;
        stage.Decision = null;
        stage.DecisionByUserId = null;
        stage.DecisionByDisplayName = null;
        stage.DecisionRationale = null;
        stage.SlaWarningSent = false;
        stage.SlaBreached = false;
        stage.EscalatedAt = null;
        stage.ConcurrencyStamp = Guid.NewGuid();

        request.Status = RequestStatus.InProgress;
        request.CurrentStageOrder = stage.SortOrder;
        request.UpdatedAt = now;
        request.ConcurrencyStamp = Guid.NewGuid();
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.RequestResubmitted,
            nameof(WorkflowRequest),
            request.Id,
            $"Resubmitted request {request.RequestNumber} to stage '{stage.Name}'.",
            new { request.RequestNumber, stage.Name },
            cancellationToken: cancellationToken);

        var detail = await ReloadDetailAsync(request.Id, cancellationToken);
        await _notifier.RequestUpdatedAsync(detail, cancellationToken);
        await _notifier.InboxChangedAsync(cancellationToken);
        return detail;
    }

    public async Task<RequestDetailDto> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadVisibleAsync(id, cancellationToken);
        if (request.RequesterId != _user.UserId && !_user.IsInRole(AppRoles.Admin))
        {
            throw new ForbiddenException("Only the requester or an administrator can cancel this request.");
        }

        if (StageTransitions.IsTerminal(request.Status))
        {
            throw new DomainException("Completed requests cannot be cancelled.");
        }

        var now = _clock.UtcNow;
        foreach (var stage in request.Stages.Where(s => s.Status is StageStatus.Pending or StageStatus.Active or StageStatus.Escalated or StageStatus.ChangesRequested))
        {
            stage.Status = StageStatus.Skipped;
            stage.CompletedAt = now;
            stage.ConcurrencyStamp = Guid.NewGuid();
        }

        request.Status = RequestStatus.Cancelled;
        request.CompletedAt = now;
        request.UpdatedAt = now;
        request.ConcurrencyStamp = Guid.NewGuid();
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.RequestCancelled,
            nameof(WorkflowRequest),
            request.Id,
            $"Cancelled request {request.RequestNumber}.",
            cancellationToken: cancellationToken);

        var detail = await ReloadDetailAsync(request.Id, cancellationToken);
        await _notifier.RequestUpdatedAsync(detail, cancellationToken);
        await _notifier.InboxChangedAsync(cancellationToken);
        return detail;
    }

    public Task<RequestDetailDto> ApproveAsync(Guid requestId, Guid stageId, StageActionRequest action, CancellationToken cancellationToken) =>
        DecideAsync(requestId, stageId, StageDecision.Approve, action, cancellationToken);

    public Task<RequestDetailDto> RequestChangesAsync(Guid requestId, Guid stageId, StageActionRequest action, CancellationToken cancellationToken) =>
        DecideAsync(requestId, stageId, StageDecision.RequestChanges, action, cancellationToken);

    public Task<RequestDetailDto> RejectAsync(Guid requestId, Guid stageId, StageActionRequest action, CancellationToken cancellationToken) =>
        DecideAsync(requestId, stageId, StageDecision.Reject, action, cancellationToken);

    private async Task<RequestDetailDto> DecideAsync(
        Guid requestId,
        Guid stageId,
        StageDecision decision,
        StageActionRequest action,
        CancellationToken cancellationToken)
    {
        StageTransitions.EnsureRationale(decision, action.Rationale);

        var request = await LoadTrackedAsync(requestId, cancellationToken);
        EnsureCanView(request);

        if (request.Status != RequestStatus.InProgress)
        {
            throw new DomainException("This request is not awaiting an approval decision.");
        }

        var stage = request.Stages.FirstOrDefault(s => s.Id == stageId)
                    ?? throw new NotFoundException("Approval stage was not found.");

        if (!StageTransitions.IsActionable(stage.Status) || request.CurrentStageOrder != stage.SortOrder)
        {
            throw new ConflictException("This stage is no longer awaiting a decision.");
        }

        if (!_user.IsInRole(AppRoles.Admin) && !_user.IsInRole(stage.RequiredRole))
        {
            throw new ForbiddenException($"This stage requires the {stage.RequiredRole} role.");
        }

        StageTransitions.EnsureIndependentDecision(request.RequesterId, _user.UserId);

        StageTransitions.EnsureConcurrency(stage.ConcurrencyStamp, action.ConcurrencyStamp);

        var now = _clock.UtcNow;
        stage.Decision = decision;
        stage.DecisionByUserId = _user.UserId;
        stage.DecisionByDisplayName = _user.DisplayName;
        stage.DecisionRationale = string.IsNullOrWhiteSpace(action.Rationale) ? null : action.Rationale.Trim();
        stage.CompletedAt = now;
        stage.ConcurrencyStamp = Guid.NewGuid();
        request.UpdatedAt = now;
        request.ConcurrencyStamp = Guid.NewGuid();

        AuditAction auditAction;
        string summary;

        switch (decision)
        {
            case StageDecision.Approve:
                stage.Status = StageStatus.Approved;
                var next = StageTransitions.NextPending(request.Stages, stage.SortOrder);
                if (next is null)
                {
                    request.Status = RequestStatus.Approved;
                    request.CompletedAt = now;
                    request.CurrentStageOrder = stage.SortOrder;
                }
                else
                {
                    ActivateStage(next, now);
                    request.CurrentStageOrder = next.SortOrder;
                }

                auditAction = AuditAction.StageApproved;
                summary = $"{_user.DisplayName} approved stage '{stage.Name}' on {request.RequestNumber}.";
                break;

            case StageDecision.RequestChanges:
                stage.Status = StageStatus.ChangesRequested;
                request.Status = RequestStatus.ChangesRequested;
                auditAction = AuditAction.StageChangesRequested;
                summary = $"{_user.DisplayName} requested changes on {request.RequestNumber}.";
                break;

            case StageDecision.Reject:
                stage.Status = StageStatus.Rejected;
                request.Status = RequestStatus.Rejected;
                request.CompletedAt = now;
                foreach (var pending in request.Stages.Where(s => s.Status == StageStatus.Pending))
                {
                    pending.Status = StageStatus.Skipped;
                    pending.CompletedAt = now;
                    pending.ConcurrencyStamp = Guid.NewGuid();
                }

                auditAction = AuditAction.StageRejected;
                summary = $"{_user.DisplayName} rejected {request.RequestNumber}.";
                break;

            default:
                throw new DomainException("Unsupported stage decision.");
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This stage was updated by another approver. Reload the request and try again.");
        }

        await _audit.WriteAsync(
            auditAction,
            nameof(WorkflowRequest),
            request.Id,
            summary,
            new { request.RequestNumber, stage.Name, decision, action.Rationale },
            cancellationToken: cancellationToken);

        var detail = await ReloadDetailAsync(request.Id, cancellationToken);
        await _notifier.RequestUpdatedAsync(detail, cancellationToken);
        await _notifier.InboxChangedAsync(cancellationToken);
        return detail;
    }

    private void ActivateFirstStage(WorkflowRequest request)
    {
        var first = request.Stages.OrderBy(s => s.SortOrder).First();
        ActivateStage(first, _clock.UtcNow);
        request.CurrentStageOrder = first.SortOrder;
    }

    private static void ActivateStage(RequestStage stage, DateTimeOffset now)
    {
        stage.Status = StageStatus.Active;
        stage.StartedAt = now;
        stage.DueAt = now.AddHours(stage.SlaHours);
        stage.SlaWarningSent = false;
        stage.SlaBreached = false;
        stage.EscalatedAt = null;
        stage.ConcurrencyStamp = Guid.NewGuid();
    }

    private IQueryable<WorkflowRequest> VisibleRequests()
    {
        var query = _db.Requests
            .Include(r => r.Template)
            .Include(r => r.Requester)
            .Include(r => r.Stages)
            .AsQueryable();

        if (_user.IsInRole(AppRoles.Admin) || _user.IsInRole(AppRoles.Approver))
        {
            return query;
        }

        return query.Where(r => r.RequesterId == _user.UserId);
    }

    private async Task<WorkflowRequest> LoadVisibleAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadTrackedAsync(id, cancellationToken);
        EnsureCanView(request);
        return request;
    }

    private async Task<WorkflowRequest> LoadOwnedMutableAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await LoadTrackedAsync(id, cancellationToken);
        if (request.RequesterId != _user.UserId && !_user.IsInRole(AppRoles.Admin))
        {
            throw new ForbiddenException("You can only modify your own requests.");
        }

        return request;
    }

    private async Task<WorkflowRequest> LoadTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Requests
            .Include(r => r.Template)
            .Include(r => r.Requester)
            .Include(r => r.Stages)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw new NotFoundException("Workflow request was not found.");

    private async Task<RequestDetailDto> ReloadDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await _db.Requests
            .Include(r => r.Template)
            .Include(r => r.Requester)
            .Include(r => r.Stages)
            .AsNoTracking()
            .FirstAsync(r => r.Id == id, cancellationToken);
        return request.ToDetail(_user, _clock.UtcNow);
    }

    private void EnsureCanView(WorkflowRequest request)
    {
        if (_user.IsInRole(AppRoles.Admin) || _user.IsInRole(AppRoles.Approver) || request.RequesterId == _user.UserId)
        {
            return;
        }

        throw new ForbiddenException("You cannot view this request.");
    }

    private async Task<string> NextRequestNumberAsync(CancellationToken cancellationToken)
    {
        var year = _clock.UtcNow.Year;
        var prefix = $"REQ-{year}-";
        var last = await _db.Requests
            .Where(r => r.RequestNumber.StartsWith(prefix))
            .OrderByDescending(r => r.RequestNumber)
            .Select(r => r.RequestNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed))
        {
            next = parsed + 1;
        }

        return $"{prefix}{next:D4}";
    }
}
