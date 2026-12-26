using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Mapping;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;

namespace WorkflowSlaEngine.Application.Services;

public sealed class TemplateService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;

    public TemplateService(IAppDbContext db, ICurrentUser user, IClock clock, IAuditLogger audit)
    {
        _db = db;
        _user = user;
        _clock = clock;
        _audit = audit;
    }

    public async Task<IReadOnlyList<TemplateDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = _db.Templates.Include(t => t.Stages).AsQueryable();
        if (!includeInactive || !_user.IsInRole(AppRoles.Admin))
        {
            query = query.Where(t => t.IsActive);
        }

        var items = await query.OrderBy(t => t.Name).ToListAsync(cancellationToken);
        return items.Select(t => t.ToDto()).ToList();
    }

    public async Task<TemplateDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await LoadAsync(id, cancellationToken);
        if (!template.IsActive && !_user.IsInRole(AppRoles.Admin))
        {
            throw new NotFoundException("Workflow template was not found.");
        }

        return template.ToDto();
    }

    public async Task<TemplateDto> CreateAsync(UpsertTemplateRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        var now = _clock.UtcNow;
        var template = new WorkflowTemplate
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Category = request.Category.Trim(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedByUserId = _user.UserId
        };

        ApplyStages(template, request.Stages);
        _db.Templates.Add(template);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.TemplateCreated,
            nameof(WorkflowTemplate),
            template.Id,
            $"Created workflow template '{template.Name}'.",
            new { template.Name, StageCount = template.Stages.Count },
            cancellationToken: cancellationToken);

        return template.ToDto();
    }

    public async Task<TemplateDto> UpdateAsync(Guid id, UpsertTemplateRequest request, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        var template = await LoadAsync(id, cancellationToken);
        template.Name = request.Name.Trim();
        template.Description = request.Description.Trim();
        template.Category = request.Category.Trim();
        template.UpdatedAt = _clock.UtcNow;

        _db.StageDefinitions.RemoveRange(template.Stages);
        template.Stages.Clear();
        ApplyStages(template, request.Stages);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.TemplateUpdated,
            nameof(WorkflowTemplate),
            template.Id,
            $"Updated workflow template '{template.Name}'.",
            new { template.Name, StageCount = template.Stages.Count },
            cancellationToken: cancellationToken);

        return template.ToDto();
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        var template = await LoadAsync(id, cancellationToken);
        template.IsActive = false;
        template.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            AuditAction.TemplateDeactivated,
            nameof(WorkflowTemplate),
            template.Id,
            $"Deactivated workflow template '{template.Name}'.",
            cancellationToken: cancellationToken);
    }

    private async Task<WorkflowTemplate> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Templates.Include(t => t.Stages).FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException("Workflow template was not found.");

    private void EnsureAdmin()
    {
        if (!_user.IsInRole(AppRoles.Admin))
        {
            throw new ForbiddenException("Only administrators can manage workflow templates.");
        }
    }

    private static void ApplyStages(WorkflowTemplate template, IReadOnlyList<UpsertStageRequest> stages)
    {
        var order = 1;
        foreach (var stage in stages)
        {
            template.Stages.Add(new WorkflowStageDefinition
            {
                Id = Guid.NewGuid(),
                TemplateId = template.Id,
                SortOrder = order++,
                Name = stage.Name.Trim(),
                Instructions = stage.Instructions.Trim(),
                RequiredRole = stage.RequiredRole.Trim(),
                SlaHours = stage.SlaHours
            });
        }
    }
}
