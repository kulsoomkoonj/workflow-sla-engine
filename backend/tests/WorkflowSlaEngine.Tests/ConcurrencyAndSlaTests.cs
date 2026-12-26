using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Infrastructure.Persistence;

namespace WorkflowSlaEngine.Tests;

[Collection("postgres")]
public sealed class ConcurrencyAndSlaTests
{
    private readonly PostgresFixture _fx;

    public ConcurrencyAndSlaTests(PostgresFixture fx)
    {
        _fx = fx;
    }

    [Fact]
    public async Task Second_approver_receives_conflict_when_stamp_is_stale()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var templates = await requester.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Production Access");
        var created = await (await requester.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            "Concurrent approval probe",
            "Used to verify optimistic concurrency.",
            "Two approvers open the same inbox item.",
            RequestPriority.High,
            null,
            "CC-SEC-04",
            true))).Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);

        var first = _fx.CreateClient();
        var second = _fx.CreateClient();
        await _fx.LoginAsync(first, "approver", "Approver123!");
        await _fx.LoginAsync(second, "admin", "Admin123!");

        var stamp = created!.Stages[0].ConcurrencyStamp;
        var winner = await first.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/approve",
            new StageActionRequest(stamp, "First decision"));
        winner.StatusCode.Should().Be(HttpStatusCode.OK);

        var loser = await second.PostAsJsonAsync(
            $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/approve",
            new StageActionRequest(stamp, "Second decision"));
        loser.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Parallel_approvals_allow_only_one_winner()
    {
        var requester = _fx.CreateClient();
        await _fx.LoginAsync(requester, "requester", "Requester123!");
        var templates = await requester.GetFromJsonAsync<List<TemplateDto>>("/api/templates", _fx.Json);
        var template = templates!.Single(t => t.Name == "Production Access");
        var created = await (await requester.PostAsJsonAsync("/api/requests", new CreateRequestDto(
            template.Id,
            "Parallel approval probe",
            "Two simultaneous posts.",
            "Race condition coverage.",
            RequestPriority.High,
            null,
            "CC-SEC-04",
            true))).Content.ReadFromJsonAsync<RequestDetailDto>(_fx.Json);

        var first = _fx.CreateClient();
        var second = _fx.CreateClient();
        await _fx.LoginAsync(first, "approver", "Approver123!");
        await _fx.LoginAsync(second, "admin", "Admin123!");
        var stamp = created!.Stages[0].ConcurrencyStamp;
        var url = $"/api/requests/{created.Id}/stages/{created.Stages[0].Id}/approve";

        var results = await Task.WhenAll(
            first.PostAsJsonAsync(url, new StageActionRequest(stamp, "A")),
            second.PostAsJsonAsync(url, new StageActionRequest(stamp, "B")));

        results.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        results.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(1);
    }

    [Fact]
    public async Task Sla_monitor_warns_then_escalates_idempotently()
    {
        using var scope = _fx.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var scanner = scope.ServiceProvider.GetRequiredService<SlaEscalationService>();

        var approaching = await db.Requests.Include(r => r.Stages)
            .SingleAsync(r => r.RequestNumber == "REQ-2026-0002");
        var breached = await db.Requests.Include(r => r.Stages)
            .SingleAsync(r => r.RequestNumber == "REQ-2026-0003");

        approaching.Stages.Single(s => s.SortOrder == 1).DueAt = DateTimeOffset.UtcNow.AddMinutes(10);
        approaching.Stages.Single(s => s.SortOrder == 1).SlaWarningSent = false;
        breached.Stages.Single(s => s.SortOrder == 1).DueAt = DateTimeOffset.UtcNow.AddHours(-2);
        breached.Stages.Single(s => s.SortOrder == 1).SlaBreached = false;
        breached.Stages.Single(s => s.SortOrder == 1).Status = StageStatus.Active;
        await db.SaveChangesAsync();

        var first = await scanner.ScanAsync(CancellationToken.None);
        first.Should().BeGreaterThan(0);

        await db.Entry(approaching.Stages.Single(s => s.SortOrder == 1)).ReloadAsync();
        await db.Entry(breached.Stages.Single(s => s.SortOrder == 1)).ReloadAsync();

        approaching.Stages.Single(s => s.SortOrder == 1).SlaWarningSent.Should().BeTrue();
        var escalated = breached.Stages.Single(s => s.SortOrder == 1);
        escalated.SlaBreached.Should().BeTrue();
        escalated.Status.Should().Be(StageStatus.Escalated);
        var count = escalated.EscalationCount;

        var second = await scanner.ScanAsync(CancellationToken.None);
        await db.Entry(escalated).ReloadAsync();
        escalated.EscalationCount.Should().Be(count);
        second.Should().Be(0);

        var audits = await db.AuditEvents.CountAsync(a =>
            a.Action == Domain.Enums.AuditAction.StageEscalated && a.EntityId == escalated.Id);
        audits.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Dashboard_metrics_include_seeded_sla_pressure()
    {
        var client = _fx.CreateClient();
        await _fx.LoginAsync(client, "admin", "Admin123!");
        var metrics = await client.GetFromJsonAsync<DashboardMetricsDto>("/api/dashboard/metrics", _fx.Json);
        metrics!.ActiveRequests.Should().BeGreaterThan(0);
        metrics.SlaComplianceRate.Should().BeGreaterThan(0);
        metrics.RequestsByStatus.Should().NotBeEmpty();
    }
}
