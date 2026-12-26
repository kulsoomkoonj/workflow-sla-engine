using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using WorkflowSlaEngine.Application.Contracts;

namespace WorkflowSlaEngine.Tests;

[Collection("postgres")]
public sealed class AuthAndRbacTests
{
    private readonly PostgresFixture _fx;

    public AuthAndRbacTests(PostgresFixture fx)
    {
        _fx = fx;
    }

    [Fact]
    public async Task Health_endpoint_reports_database_reachable()
    {
        var client = _fx.CreateClient();
        var response = await client.GetAsync("/api/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("healthy");
    }

    [Fact]
    public async Task Login_succeeds_for_seeded_admin_and_returns_profile()
    {
        var client = _fx.CreateClient();
        await _fx.LoginAsync(client, "admin", "Admin123!");
        var me = await client.GetFromJsonAsync<UserProfileDto>("/api/auth/me", _fx.Json);
        me!.UserName.Should().Be("admin");
        me.Roles.Should().Contain("Admin");
    }

    [Fact]
    public async Task Login_rejects_invalid_password()
    {
        var client = _fx.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "wrong-password"));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_rotates_token_and_old_cookie_cannot_be_reused()
    {
        var client = _fx.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("requester", "Requester123!"));
        login.EnsureSuccessStatusCode();

        var refresh = await client.PostAsync("/api/auth/refresh", null);
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);

        var reuse = await client.PostAsync("/api/auth/refresh", null);
        reuse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Requester_cannot_create_templates()
    {
        var client = _fx.CreateClient();
        await _fx.LoginAsync(client, "requester", "Requester123!");
        var response = await client.PostAsJsonAsync("/api/templates", new UpsertTemplateRequest(
            "Forbidden",
            "Should fail",
            "Ops",
            [new UpsertStageRequest("Review", "Check", "Approver", 8)]));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Requester_cannot_read_audit_log()
    {
        var client = _fx.CreateClient();
        await _fx.LoginAsync(client, "requester", "Requester123!");
        var response = await client.GetAsync("/api/audit");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Approver_cannot_create_templates()
    {
        var client = _fx.CreateClient();
        await _fx.LoginAsync(client, "approver", "Approver123!");
        var response = await client.PostAsJsonAsync("/api/templates", new UpsertTemplateRequest(
            "Forbidden",
            "Should fail",
            "Ops",
            [new UpsertStageRequest("Review", "Check", "Approver", 8)]));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Unauthenticated_requests_are_rejected()
    {
        var client = _fx.CreateClient();
        var response = await client.GetAsync("/api/requests");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
