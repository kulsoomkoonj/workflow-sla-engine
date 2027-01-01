using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Tests;

[Collection("postgres")]
public sealed class SelfDecisionTests
{
    private readonly PostgresFixture _fx;

    public SelfDecisionTests(PostgresFixture fx)
    {
        _fx = fx;
    }

    [Fact]
    public async Task Admin_cannot_approve_a_request_they_submitted()
    {
        var created = await SubmitAsAdminAsync("Self approval probe");
        created.CanActOnCurrentStage.Should().BeFalse();

        var admin = await AdminClientAsync();
        var response = await admin.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/approve",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Self approved"));

        await AssertForbiddenSelfDecisionAsync(response);
        await AssertStillAwaitingDecisionAsync(admin, created);
    }

    [Fact]
    public async Task Admin_cannot_reject_a_request_they_submitted()
    {
        var created = await SubmitAsAdminAsync("Self rejection probe");
        var admin = await AdminClientAsync();
        var response = await admin.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/reject",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Self rejected"));

        await AssertForbiddenSelfDecisionAsync(response);
        await AssertStillAwaitingDecisionAsync(admin, created);
    }

    [Fact]
    public async Task Admin_cannot_request_changes_on_a_request_they_submitted()
    {
        var created = await SubmitAsAdminAsync("Self return probe");
        var admin = await AdminClientAsync();
        var response = await admin.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/request-changes",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Need more detail"));

        await AssertForbiddenSelfDecisionAsync(response);
        await AssertStillAwaitingDecisionAsync(admin, created);
    }

    [Fact]
    public async Task Approver_can_still_decide_on_another_users_request()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var created = await SubmitAsync(requester, "Independent approval probe");
        created.CanActOnCurrentStage.Should().BeFalse();

        var loaded = await requester.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", _fx.Json);
        loaded!.CanActOnCurrentStage.Should().BeFalse();

        var approver = _fx.CreateClient();
        await _fx.LoginAsync(approver, "approver", "Approver123!");
        var visible = await approver.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", _fx.Json);
        visible!.CanActOnCurrentStage.Should().BeTrue();

        var approved = await approver.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/approve",
            new StageActionRequest(created.Stages[0].ConcurrencyStamp, "Looks good"));
        approved.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await approved.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);
        detail!.Stages[0].Status.Should().Be(StageStatus.Approved);
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var admin = _fx.CreateClient();
        await _fx.LoginAsync(admin, "admin", "Admin123!");
        return admin;
    }

    private async Task<RequestDetailDto> SubmitAsAdminAsync(string title)
    {
        var admin = await AdminClientAsync();
        return await SubmitAsync(admin, title);
    }

    private async Task<RequestDetailDto> SubmitAsync(HttpClient client, string title)
    {
        var templates = await client.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Production Access");
        var createdResponse = await client.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            title,
            "Used to verify requesters cannot decide on their own work.",
            "Segregation of duties coverage.",
            RequestPriority.High,
            null,
            "CC-SEC-04",
            true));
        createdResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await createdResponse.Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json))!;
    }

    private async Task AssertForbiddenSelfDecisionAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("You cannot decide on a request you submitted.");
    }

    private async Task AssertStillAwaitingDecisionAsync(HttpClient client, RequestDetailDto created)
    {
        var loaded = await client.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", _fx.Json);
        loaded!.Status.Should().Be(RequestStatus.InProgress);
        loaded.Stages[0].Status.Should().Be(StageStatus.Active);
        loaded.CanActOnCurrentStage.Should().BeFalse();
    }
}
