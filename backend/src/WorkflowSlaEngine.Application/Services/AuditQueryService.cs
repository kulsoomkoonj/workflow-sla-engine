using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;

namespace WorkflowSlaEngine.Application.Services;

public sealed class AuditQueryService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public AuditQueryService(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PagedResult<AuditEventDto>> ListAsync(
        AuditAction? action,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (!_user.IsInRole(AppRoles.Admin) && !_user.IsInRole(AppRoles.Approver))
        {
            throw new ForbiddenException("Audit history is available to administrators and approvers.");
        }

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.AuditEvents.AsQueryable();
        if (action is not null)
        {
            query = query.Where(e => e.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Summary.ToLower().Contains(term)
                || e.ActorDisplayName.ToLower().Contains(term)
                || e.EntityType.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new AuditEventDto(
                e.Id,
                e.OccurredAt,
                e.ActorUserId,
                e.ActorDisplayName,
                e.Action,
                e.EntityType,
                e.EntityId,
                e.Summary,
                e.DetailsJson))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditEventDto>(items, total, page, pageSize);
    }
}
