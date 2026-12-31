using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Infrastructure.Persistence;

namespace WorkflowSlaEngine.Tests;

[Collection("postgres")]
public sealed class DemoSeedStartupTests
{
    private static readonly SemaphoreSlim HostGate = new(1, 1);

    [Fact]
    public async Task Default_startup_does_not_create_demo_accounts()
    {
        await using var host = await SeededApiHost.StartAsync("Staging", seedDemoData: null);

        (await host.UserExistsAsync("admin")).Should().BeFalse();
        (await host.UserExistsAsync("approver")).Should().BeFalse();
        (await host.UserExistsAsync("requester")).Should().BeFalse();
        (await host.TemplateCountAsync()).Should().Be(0);

        var login = await host.Client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "Admin123!"));
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Production_never_seeds_demo_accounts_even_when_flag_is_enabled()
    {
        await using var host = await SeededApiHost.StartAsync("Production", seedDemoData: true);

        (await host.UserExistsAsync("admin")).Should().BeFalse();
        (await host.TemplateCountAsync()).Should().Be(0);

        var login = await host.Client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "Admin123!"));
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Opt_in_flag_seeds_demo_accounts_outside_production()
    {
        await using var host = await SeededApiHost.StartAsync("Staging", seedDemoData: true);

        (await host.UserExistsAsync("admin")).Should().BeTrue();
        (await host.TemplateCountAsync()).Should().BeGreaterThan(0);

        var login = await host.Client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "Admin123!"));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Development_seeds_demo_accounts_by_default()
    {
        await using var host = await SeededApiHost.StartAsync("Development", seedDemoData: null);

        (await host.UserExistsAsync("admin")).Should().BeTrue();
        var login = await host.Client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "Admin123!"));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed class SeededApiHost : IAsyncDisposable
    {
        private readonly string _adminConnection;
        private readonly string _databaseName;
        private readonly WebApplicationFactory<Program> _factory;

        private SeededApiHost(
            string adminConnection,
            string databaseName,
            WebApplicationFactory<Program> factory,
            HttpClient client)
        {
            _adminConnection = adminConnection;
            _databaseName = databaseName;
            _factory = factory;
            Client = client;
        }

        public HttpClient Client { get; }

        public static async Task<SeededApiHost> StartAsync(string environment, bool? seedDemoData)
        {
            await HostGate.WaitAsync();
            try
            {
                var admin = Environment.GetEnvironmentVariable("TEST_ADMIN_CONNECTION")
                            ?? "Host=127.0.0.1;Port=5432;Database=postgres;Username=workflow;Password=workflow";
                var databaseName = $"workflow_sla_seed_{Guid.NewGuid():N}";

                await using (var conn = new NpgsqlConnection(admin))
                {
                    await conn.OpenAsync();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = $"CREATE DATABASE \"{databaseName}\"";
                    await cmd.ExecuteNonQueryAsync();
                }

                var connectionString = admin.Replace("Database=postgres", $"Database={databaseName}");
                var factory = new EnvironmentApiFactory(connectionString, environment, seedDemoData);
                var client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

                return new SeededApiHost(admin, databaseName, factory, client);
            }
            catch
            {
                HostGate.Release();
                throw;
            }
        }

        public async Task<bool> UserExistsAsync(string userName)
        {
            using var scope = _factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            return await users.FindByNameAsync(userName) is not null;
        }

        public async Task<int> TemplateCountAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return await db.Templates.CountAsync();
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _factory.DisposeAsync();
            await PostgresFixture.DropDatabaseAsync(_adminConnection, _databaseName);
            HostGate.Release();
        }
    }

    private sealed class EnvironmentApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;
        private readonly string _environment;
        private readonly bool? _seedDemoData;

        public EnvironmentApiFactory(string connectionString, string environment, bool? seedDemoData)
        {
            _connectionString = connectionString;
            _environment = environment;
            _seedDemoData = seedDemoData;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environment);
            builder.UseSetting("ConnectionStrings:Default", _connectionString);
            builder.UseSetting("SlaMonitor:Enabled", "false");
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-must-be-32-chars!");
            builder.UseSetting("Jwt:Issuer", "workflow-sla-engine");
            builder.UseSetting("Jwt:Audience", "workflow-sla-engine");
            if (_seedDemoData is not null)
            {
                builder.UseSetting("Seed:DemoData", _seedDemoData.Value ? "true" : "false");
            }
        }
    }
}
