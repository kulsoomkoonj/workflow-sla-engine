using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WorkflowSlaEngine.Infrastructure.Seeding;

namespace WorkflowSlaEngine.Tests;

public sealed class DemoSeedGateTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("true")]
    public void Production_never_seeds_demo_data(string? flag)
    {
        var logger = new ListLogger();
        var allowed = DemoSeedGate.ShouldSeedDemoData(
            new StubHostEnvironment(Environments.Production),
            BuildConfig(flag),
            logger);

        allowed.Should().BeFalse();
        if (flag == "true")
        {
            logger.Entries.Should().Contain(entry =>
                entry.Level == LogLevel.Warning
                && entry.Message.Contains("Production", StringComparison.OrdinalIgnoreCase)
                && entry.Message.Contains("never created", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Default_configuration_does_not_seed_outside_development()
    {
        var allowed = DemoSeedGate.ShouldSeedDemoData(
            new StubHostEnvironment(Environments.Staging),
            BuildConfig(null),
            new ListLogger());

        allowed.Should().BeFalse();
    }

    [Fact]
    public void Explicit_false_does_not_seed_in_development()
    {
        var allowed = DemoSeedGate.ShouldSeedDemoData(
            new StubHostEnvironment(Environments.Development),
            BuildConfig("false"),
            new ListLogger());

        allowed.Should().BeFalse();
    }

    [Fact]
    public void Development_seeds_by_default_when_flag_is_unset()
    {
        var allowed = DemoSeedGate.ShouldSeedDemoData(
            new StubHostEnvironment(Environments.Development),
            BuildConfig(null),
            new ListLogger());

        allowed.Should().BeTrue();
    }

    [Fact]
    public void Opt_in_flag_enables_seeding_outside_production()
    {
        var allowed = DemoSeedGate.ShouldSeedDemoData(
            new StubHostEnvironment(Environments.Staging),
            BuildConfig("true"),
            new ListLogger());

        allowed.Should().BeTrue();
    }

    private static IConfiguration BuildConfig(string? flag)
    {
        var values = new Dictionary<string, string?>();
        if (flag is not null)
        {
            values[DemoSeedGate.ConfigKey] = flag;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public StubHostEnvironment(string environmentName)
        {
            EnvironmentName = environmentName;
        }

        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "WorkflowSlaEngine.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class ListLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose()
            {
            }
        }
    }
}
