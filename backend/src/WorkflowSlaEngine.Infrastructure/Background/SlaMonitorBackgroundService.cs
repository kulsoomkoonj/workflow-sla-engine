using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkflowSlaEngine.Application.Options;
using WorkflowSlaEngine.Application.Services;

namespace WorkflowSlaEngine.Infrastructure.Background;

public sealed class SlaMonitorBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<SlaMonitorOptions> _options;
    private readonly ILogger<SlaMonitorBackgroundService> _logger;

    public SlaMonitorBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<SlaMonitorOptions> options,
        ILogger<SlaMonitorBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(Math.Max(_options.Value.PollIntervalSeconds, 5));
        _logger.LogInformation("SLA monitor started with a {IntervalSeconds}s poll interval.", delay.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var scanner = scope.ServiceProvider.GetRequiredService<SlaEscalationService>();
                await scanner.ScanAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SLA monitor scan failed.");
            }

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
