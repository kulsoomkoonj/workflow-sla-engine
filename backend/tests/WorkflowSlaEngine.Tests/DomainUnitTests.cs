using FluentAssertions;
using WorkflowSlaEngine.Application.Services;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Domain.Exceptions;
using WorkflowSlaEngine.Domain.Workflow;

namespace WorkflowSlaEngine.Tests;

public sealed class DomainUnitTests
{
    [Fact]
    public void Reject_without_rationale_fails_validation()
    {
        var act = () => StageTransitions.EnsureRationale(StageDecision.Reject, " ");
        act.Should().Throw<ValidationFailedException>();
    }

    [Fact]
    public void Stale_concurrency_stamp_raises_conflict()
    {
        var act = () => StageTransitions.EnsureConcurrency(Guid.NewGuid(), Guid.NewGuid());
        act.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Self_decision_is_forbidden()
    {
        var userId = Guid.NewGuid();
        var act = () => StageTransitions.EnsureIndependentDecision(userId, userId);
        act.Should().Throw<ForbiddenException>()
            .WithMessage("You cannot decide on a request you submitted.");
    }

    [Fact]
    public void Decision_by_a_different_user_is_allowed()
    {
        var act = () => StageTransitions.EnsureIndependentDecision(Guid.NewGuid(), Guid.NewGuid());
        act.Should().NotThrow();
    }

    [Fact]
    public void Sla_state_marks_overdue_active_stage_as_breached()
    {
        var stage = new RequestStage
        {
            Status = StageStatus.Active,
            SlaHours = 8,
            DueAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        SlaCalculator.State(stage, DateTimeOffset.UtcNow).Should().Be("breached");
    }

    [Fact]
    public void Warning_window_never_drops_below_configured_minimum()
    {
        var window = SlaCalculator.WarningWindow(1, 0.25, 15);
        window.Should().Be(TimeSpan.FromMinutes(15));
    }
}
