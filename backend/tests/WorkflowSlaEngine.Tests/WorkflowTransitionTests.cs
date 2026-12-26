using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Tests;

[Collection("postgres")]
public sealed class WorkflowTransitionTests
{
    private readonly PostgresFixture _fx;

    public WorkflowTransitionTests(PostgresFixture fx)
    {
        _fx = fx;
    }

    [Fact]
    public async Task Multi_stage_request_advances_through_approval_and_completes()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var templates = await requester.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Cloud Infrastructure Budget");

        var createdResponse = await requester.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            "Scale analytics warehouse",
            "Add warehouse capacity for finance close.",
            "Close currently waits on query queues.",
            RequestPriority.High,
            6400,
            "CC-CLOUD-19",
            true));
        createdResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createdResponse.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);
        created!.Status.Should().Be(RequestStatus.InProgress);
        created.Stages.Should().HaveCount(3);
        created.Stages[0].Status.Should().Be(StageStatus.Active);

        var approver = _fx.CreateClient();
        await _fx.LoginAsync(approver, "approver", "Approver123!");
        var afterFirst = await ApproveAsync(approver, created, created.Stages[0]);
        afterFirst.Stages[0].Status.Should().Be(StageStatus.Approved);
        afterFirst.Stages[1].Status.Should().Be(StageStatus.Active);

        var afterSecond = await ApproveAsync(approver, afterFirst, afterFirst.Stages[1]);
        afterSecond.Stages[2].Status.Should().Be(StageStatus.Active);
        afterSecond.Stages[2].RequiredRole.Should().Be("Admin");

        var forbidden = await approver.PostAsJsonAsync(
            $"/api/requests/{afterSecond.Id}/stages/{afterSecond.Stages[2].Id}/approve",
            new StageActionRequest(afterSecond.Stages[2].ConcurrencyStamp, "Looks good"));
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = _fx.CreateClient();
        await _fx.LoginAsync(admin, "admin", "Admin123!");
        var completed = await ApproveAsync(admin, afterSecond, afterSecond.Stages[2]);
        completed.Status.Should().Be(RequestStatus.Approved);
        completed.Stages.Should().OnlyContain(s => s.Status == StageStatus.Approved);
    }

    [Fact]
    public async Task Reject_requires_rationale_and_closes_the_request()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var templates = await requester.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Production Access");

        var created = await (await requester.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            "Temporary prod read",
            "Need read access for incident review.",
            "INC-9001",
            RequestPriority.Critical,
            null,
            "CC-SEC-04",
            true))).Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);

        var approver = _fx.CreateClient();
        await _fx.LoginAsync(approver, "approver", "Approver123!");

        var missing = await approver.PostAsJsonAsync(
            $"/api/requests/{created!.Id}/stages/{created.Stages[0].Id}/reject",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, " "));
        missing.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var rejectedResponse = await approver.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/reject",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Scope is broader than the incident requires."));
        rejectedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var rejected = await rejectedResponse.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);
        rejected!.Status.Should().Be(RequestStatus.Rejected);
        rejected.Stages[0].DecisionRationale.Should().Contain("broader");
    }

    [Fact]
    public async Task Request_changes_returns_work_to_the_requester_for_resubmission()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var templates = await requester.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Vendor Onboarding");

        var created = await (await requester.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            "Onboard Contoso Freight",
            "New freight partner.",
            "Need coverage in DACH.",
            RequestPriority.Normal,
            0,
            "CC-OPS-11",
            true))).Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);

        var approver = _fx.CreateClient();
        await _fx.LoginAsync(approver, "approver", "Approver123!");
        var returnedResponse = await approver.PostAsJsonAsync(
            $"/api/requests/{created!.Id}/stages/{created.Stages[0].Id}/request-changes",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Attach the insurance certificate."));
        var returned = await returnedResponse.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);
        returned!.Status.Should().Be(RequestStatus.ChangesRequested);

        var resubmitted = await (await requester.PostAsync($"/api/requests/{created.Id}/resubmit", null))
            .Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);
        resubmitted!.Status.Should().Be(RequestStatus.InProgress);
        resubmitted.Stages[0].Status.Should().Be(StageStatus.Active);
    }

    private async Task<RequestDetailDto> ApproveAsync(HttpClient client, RequestDetailDto request, RequestStageDto stage)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/requests/{request.Id}/stages/{stage.Id}/approve",
            new StageActionRequest(stage.ConcurrencyStamp, "Approved"));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json))!;
    }
}
