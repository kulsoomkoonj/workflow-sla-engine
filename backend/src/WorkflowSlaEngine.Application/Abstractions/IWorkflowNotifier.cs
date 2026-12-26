using WorkflowSlaEngine.Application.Contracts;

namespace WorkflowSlaEngine.Application.Abstractions;

public interface IWorkflowNotifier
{
    Task RequestUpdatedAsync(RequestDetailDto request, CancellationToken cancellationToken = default);
    Task SlaAlertAsync(SlaAlertDto alert, CancellationToken cancellationToken = default);
    Task InboxChangedAsync(CancellationToken cancellationToken = default);
}
