using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Infrastructure.Persistence;
using WorkflowSlaEngine.Infrastructure.Seeding;

namespace WorkflowSlaEngine.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    public string DatabaseName { get; } = $"workflow_sla_test_{Guid.NewGuid():N}";
    public string ConnectionString { get; private set; } = string.Empty;
    public ApiFactory Factory { get; private set; } = null!;
    public JsonSerializerOptions Json { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task InitializeAsync()
    {
        var admin = Environment.GetEnvironmentVariable("TEST_ADMIN_CONNECTION")
                    ?? "Host=127.0.0.1;Port=5432;Database=postgres;Username=workflow;Password=workflow";
        await using (var conn = new NpgsqlConnection(admin))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"CREATE DATABASE \"{DatabaseName}\"";
            await cmd.ExecuteNonQueryAsync();
        }

        ConnectionString = admin.Replace("Database=postgres", $"Database={DatabaseName}");
        Factory = new ApiFactory(ConnectionString);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        var admin = Environment.GetEnvironmentVariable("TEST_ADMIN_CONNECTION")
                    ?? "Host=127.0.0.1;Port=5432;Database=postgres;Username=workflow;Password=workflow";
        await DropDatabaseAsync(admin, DatabaseName);
    }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    public async Task<string> LoginAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password));
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.AccessToken);
        return payload.AccessToken;
    }

    public static async Task DropDatabaseAsync(string adminConnection, string databaseName)
    {
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(adminConnection);
        await conn.OpenAsync();
        await using (var terminate = conn.CreateCommand())
        {
            terminate.CommandText = "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @name AND pid <> pg_backend_pid();";
            terminate.Parameters.AddWithValue("name", databaseName);
            await terminate.ExecuteNonQueryAsync();
        }

        await using var drop = conn.CreateCommand();
        drop.CommandText = $"DROP DATABASE IF EXISTS \"{databaseName}\"";
        await drop.ExecuteNonQueryAsync();
    }
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public ApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("SlaMonitor:Enabled", "false");
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-must-be-32-chars!");
        builder.UseSetting("Jwt:Issuer", "workflow-sla-engine");
        builder.UseSetting("Jwt:Audience", "workflow-sla-engine");
    }
}

[CollectionDefinition("postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>;
