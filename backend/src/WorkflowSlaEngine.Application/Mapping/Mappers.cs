using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Workflow;

namespace WorkflowSlaEngine.Application.Mapping;

public static class Mappers
{
    public static TemplateDto ToDto(this WorkflowTemplate template) =>
        new(
            template.Id,
            template.Name,
            template.Description,
            template.Category,
            template.IsActive,
            template.CreatedAt,
            template.UpdatedAt,
            template.Stages.OrderBy(s => s.SortOrder).Select(s => new StageDefinitionDto(
                s.Id, s.SortOrder, s.Name, s.Instructions, s.RequiredRole, s.SlaHours)).ToList());

    public static RequestStageDto ToDto(this RequestStage stage, DateTimeOffset now) =>
        new(
            stage.Id,
            stage.SortOrder,
            stage.Name,
            stage.Instructions,
            stage.RequiredRole,
            stage.SlaHours,
            stage.Status,
            stage.StartedAt,
            stage.DueAt,
            stage.CompletedAt,
            stage.DecisionByDisplayName,
            stage.Decision,
            stage.DecisionRationale,
            stage.SlaWarningSent,
            stage.SlaBreached,
            stage.EscalatedAt,
            stage.EscalationCount,
            stage.ConcurrencyStamp,
            SlaCalculator.RemainingHours(stage, now),
            SlaCalculator.State(stage, now));

    public static RequestListItemDto ToListItem(this WorkflowRequest request, DateTimeOffset now)
    {
        var current = request.Stages
            .Where(s => StageTransitions.IsActionable(s.Status) || s.Status == StageStatus.ChangesRequested)
            .OrderBy(s => s.SortOrder)
            .FirstOrDefault()
            ?? request.Stages.OrderBy(s => s.SortOrder).LastOrDefault(s => s.Status != StageStatus.Pending);

        return new RequestListItemDto(
            request.Id,
            request.RequestNumber,
            request.Title,
            request.Template.Name,
            request.Template.Category,
            request.Status,
            request.Priority,
            request.Requester.DisplayName,
            current?.Name,
            current?.RequiredRole,
            current?.DueAt,
            current is null ? null : SlaCalculator.State(current, now),
            request.CreatedAt,
            request.UpdatedAt);
    }

    public static RequestDetailDto ToDetail(this WorkflowRequest request, ICurrentUser user, DateTimeOffset now)
    {
        var current = request.Stages.FirstOrDefault(s => StageTransitions.IsActionable(s.Status));
        var canAct = current is not null
                     && request.Status == RequestStatus.InProgress
                     && request.RequesterId != user.UserId
                     && (user.IsInRole(AppRoles.Admin) || user.IsInRole(current.RequiredRole));
        var canEdit = request.RequesterId == user.UserId
                      && request.Status is RequestStatus.Draft or RequestStatus.ChangesRequested;
        var canCancel = (request.RequesterId == user.UserId || user.IsInRole(AppRoles.Admin))
                        && !StageTransitions.IsTerminal(request.Status);

        return new RequestDetailDto(
            request.Id,
            request.RequestNumber,
            request.TemplateId,
            request.Template.Name,
            request.Template.Category,
            request.RequesterId,
            request.Requester.DisplayName,
            request.Title,
            request.Description,
            request.BusinessJustification,
            request.Priority,
            request.Amount,
            request.CostCenter,
            request.Status,
            request.CurrentStageOrder,
            request.CreatedAt,
            request.UpdatedAt,
            request.SubmittedAt,
            request.CompletedAt,
            request.ConcurrencyStamp,
            request.Stages.OrderBy(s => s.SortOrder).Select(s => s.ToDto(now)).ToList(),
            canAct,
            canEdit,
            canCancel);
    }
}
