using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WorkflowSlaEngine.Api.Hubs;

[Authorize]
public sealed class WorkflowHub : Hub
{
    public const string Route = "/hubs/workflows";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
        }

        if (Context.User?.IsInRole("Admin") == true || Context.User?.IsInRole("Approver") == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "approvers");
        }

        await base.OnConnectedAsync();
    }

    public Task JoinRequest(string requestId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"request:{requestId}");

    public Task LeaveRequest(string requestId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"request:{requestId}");
}
