namespace WorkflowSlaEngine.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
