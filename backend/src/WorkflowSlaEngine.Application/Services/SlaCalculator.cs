using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Application.Services;

public static class SlaCalculator
{
    public static string State(RequestStage stage, DateTimeOffset now)
    {
        if (stage.Status is StageStatus.Approved or StageStatus.Rejected or StageStatus.ChangesRequested or StageStatus.Skipped)
        {
            return stage.SlaBreached ? "completed-late" : "completed";
        }

        if (stage.DueAt is null || stage.Status is StageStatus.Pending)
        {
            return "idle";
        }

        if (stage.SlaBreached || stage.Status == StageStatus.Escalated || now >= stage.DueAt)
        {
            return "breached";
        }

        var remaining = stage.DueAt.Value - now;
        var window = TimeSpan.FromHours(Math.Max(stage.SlaHours, 1));
        if (stage.SlaWarningSent || remaining <= TimeSpan.FromTicks((long)(window.Ticks * 0.25)))
        {
            return "approaching";
        }

        return "healthy";
    }

    public static double? RemainingHours(RequestStage stage, DateTimeOffset now)
    {
        if (stage.DueAt is null)
        {
            return null;
        }

        return Math.Round((stage.DueAt.Value - now).TotalHours, 2);
    }

    public static TimeSpan WarningWindow(int slaHours, double ratio, int minimumMinutes)
    {
        var proportional = TimeSpan.FromHours(Math.Max(slaHours, 1) * ratio);
        var minimum = TimeSpan.FromMinutes(Math.Max(minimumMinutes, 1));
        return proportional < minimum ? minimum : proportional;
    }
}
