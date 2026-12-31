using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WorkflowSlaEngine.Infrastructure.Seeding;

public static class DemoSeedGate
{
    public const string ConfigKey = "Seed:DemoData";

    public static bool ShouldSeedDemoData(
        IHostEnvironment environment,
        IConfiguration configuration,
        ILogger logger)
    {
        var flagConfigured = configuration[ConfigKey] is not null;
        var requested = configuration.GetValue(ConfigKey, false);

        if (environment.IsProduction())
        {
            if (requested)
            {
                logger.LogWarning(
                    "Seed:DemoData is enabled in Production and will be ignored. Published demo accounts with known credentials are never created in Production.");
            }
            else
            {
                logger.LogInformation("Skipping demo data seeding in Production.");
            }

            return false;
        }

        if (requested)
        {
            logger.LogInformation("Demo data seeding is enabled by Seed:DemoData.");
            return true;
        }

        if (environment.IsDevelopment() && !flagConfigured)
        {
            logger.LogInformation("Demo data seeding is enabled by default in Development.");
            return true;
        }

        logger.LogInformation(
            "Demo data seeding is disabled. Set Seed:DemoData=true to create published demo accounts outside Production.");
        return false;
    }
}
