using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;

namespace WorkflowSlaEngine.Domain.Workflow;

public static class StageTransitions
{
    public static bool IsActionable(StageStatus status) =>
        status is StageStatus.Active or StageStatus.Escalated;

    public static bool IsTerminal(RequestStatus status) =>
        status is RequestStatus.Approved or RequestStatus.Rejected or RequestStatus.Cancelled;

    public static void EnsureConcurrency(Guid actual, Guid expected)
    {
        if (actual != expected)
        {
            throw new ConflictException(
                "This stage was updated by another approver. Reload the request and try again.");
        }
    }

    public static void EnsureIndependentDecision(Guid requesterId, Guid actorUserId)
    {
        if (requesterId == actorUserId)
        {
            throw new ForbiddenException("You cannot decide on a request you submitted.");
        }
    }

    public static void EnsureRationale(StageDecision decision, string? rationale)
    {
        if (decision is StageDecision.Reject or StageDecision.RequestChanges
            && string.IsNullOrWhiteSpace(rationale))
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["rationale"] = ["A rationale is required when rejecting or requesting changes."]
            });
        }
    }

    public static RequestStage? NextPending(IEnumerable<RequestStage> stages, int currentOrder) =>
        stages.Where(s => s.SortOrder > currentOrder)
            .OrderBy(s => s.SortOrder)
            .FirstOrDefault();
}
