using Microsoft.AspNetCore.SignalR;
using WorkflowSlaEngine.Api.Hubs;
using WorkflowSlaEngine.Application.Abstractions;
using WorkflowSlaEngine.Application.Contracts;

namespace WorkflowSlaEngine.Api.Realtime;

public sealed class SignalRWorkflowNotifier : IWorkflowNotifier
{
    private readonly IHubContext<WorkflowHub> _hub;

    public SignalRWorkflowNotifier(IHubContext<WorkflowHub> hub)
    {
        _hub = hub;
    }

    public async Task RequestUpdatedAsync(RequestDetailDto request, CancellationToken cancellationToken = default)
    {
        await _hub.Clients.Group($"request:{request.Id}").SendAsync("requestUpdated", request, cancellationToken);
        await _hub.Clients.Group($"user:{request.RequesterId}").SendAsync("requestUpdated", request, cancellationToken);
        await _hub.Clients.Group("approvers").SendAsync("requestUpdated", request, cancellationToken);
    }

    public Task SlaAlertAsync(SlaAlertDto alert, CancellationToken cancellationToken = default) =>
        _hub.Clients.All.SendAsync("slaAlert", alert, cancellationToken);

    public Task InboxChangedAsync(CancellationToken cancellationToken = default) =>
        _hub.Clients.Group("approvers").SendAsync("inboxChanged", cancellationToken);
}
