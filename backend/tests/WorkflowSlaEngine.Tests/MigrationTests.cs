using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WorkflowSlaEngine.Infrastructure.Persistence;

namespace WorkflowSlaEngine.Tests;

public sealed class MigrationTests
{
    [Fact]
    public async Task Migrations_apply_cleanly_to_an_empty_database()
    {
        var database = $"workflow_sla_mig_{Guid.NewGuid():N}";
        var admin = Environment.GetEnvironmentVariable("TEST_ADMIN_CONNECTION")
                    ?? "Host=127.0.0.1;Port=5432;Database=postgres;Username=workflow;Password=workflow";

        await using (var conn = new NpgsqlConnection(admin))
        {
            await conn.OpenAsync();
            await using var create = conn.CreateCommand();
            create.CommandText = $"CREATE DATABASE \"{database}\"";
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            var cs = admin.Replace("Database=postgres", $"Database={database}");
            var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options;
            await using var db = new AppDbContext(options);
            await db.Database.MigrateAsync();

            var applied = await db.Database.GetAppliedMigrationsAsync();
            applied.Should().ContainSingle(name => name.Contains("InitialCreate"));

            (await db.Templates.CountAsync()).Should().Be(0);
            (await db.AuditEvents.CountAsync()).Should().Be(0);

            await using var verify = new NpgsqlConnection(cs);
            await verify.OpenAsync();
            await using var tables = verify.CreateCommand();
            tables.CommandText = """
                SELECT COUNT(*) FROM information_schema.tables
                WHERE table_schema = 'public'
                  AND table_name IN ('workflow_templates','workflow_requests','request_stages','audit_events','refresh_tokens');
                """;
            var count = (long)(await tables.ExecuteScalarAsync() ?? 0);
            count.Should().Be(5);
        }
        finally
        {
            await PostgresFixture.DropDatabaseAsync(admin, database);
        }
    }
}
