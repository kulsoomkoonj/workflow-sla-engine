namespace WorkflowSlaEngine.Application.Options;

public sealed class SlaMonitorOptions
{
    public const string SectionName = "SlaMonitor";

    public bool Enabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 20;
    public double WarningThresholdRatio { get; set; } = 0.25;
    public int MinimumWarningMinutes { get; set; } = 15;
}
