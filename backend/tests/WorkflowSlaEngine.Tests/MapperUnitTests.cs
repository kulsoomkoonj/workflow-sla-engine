using FluentAssertions;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Mapping;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Tests;

public sealed class MapperUnitTests
{
    [Fact]
    public void Requester_cannot_act_on_their_own_in_progress_request()
    {
        var requesterId = Guid.NewGuid();
        var request = InProgressRequest(requesterId, AppRoles.Admin);
        var adminRequester = new FakeCurrentUser(requesterId, AppRoles.Admin, AppRoles.Approver, AppRoles.Requester);

        var detail = request.ToDetail(adminRequester, DateTimeOffset.UtcNow);

        detail.CanActOnCurrentStage.Should().BeFalse();
        detail.CanCancel.Should().BeTrue();
    }

    [Fact]
    public void Approver_can_act_on_another_users_matching_stage()
    {
        var request = InProgressRequest(Guid.NewGuid(), AppRoles.Approver);
        var approver = new FakeCurrentUser(Guid.NewGuid(), AppRoles.Approver);

        var detail = request.ToDetail(approver, DateTimeOffset.UtcNow);

        detail.CanActOnCurrentStage.Should().BeTrue();
    }

    private static WorkflowRequest InProgressRequest(Guid requesterId, string requiredRole)
    {
        var now = DateTimeOffset.UtcNow;
        return new WorkflowRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = "REQ-2026-0099",
            TemplateId = Guid.NewGuid(),
            RequesterId = requesterId,
            Title = "Self decision probe",
            Description = "Used to verify mapper authorization flags.",
            BusinessJustification = "Segregation of duties.",
            Status = RequestStatus.InProgress,
            CurrentStageOrder = 1,
            CreatedAt = now,
            UpdatedAt = now,
            SubmittedAt = now,
            Template = new WorkflowTemplate { Name = "Production Access", Category = "Security" },
            Requester = new ApplicationUser { Id = requesterId, DisplayName = "Amina Rahman" },
            Stages =
            [
                new RequestStage
                {
                    Id = Guid.NewGuid(),
                    SortOrder = 1,
                    Name = "Security Review",
                    RequiredRole = requiredRole,
                    SlaHours = 8,
                    Status = StageStatus.Active,
                    StartedAt = now,
                    DueAt = now.AddHours(8)
                }
            ]
        };
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public FakeCurrentUser(Guid userId, params string[] roles)
        {
            UserId = userId;
            Roles = roles;
        }

        public bool IsAuthenticated => true;
        public Guid UserId { get; }
        public string DisplayName => "Test User";
        public string UserName => "test";
        public IReadOnlyCollection<string> Roles { get; }
        public bool IsInRole(string role) => Roles.Contains(role);
    }
}
