using Custody.Application.Contracts;
using Custody.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Custody.Api.Hubs;

public interface ICustodyHubClient
{
    Task OnCustodyStateChanged(CustodyStateChangedNotification notification);
}

public sealed class CustodyHub : Hub<ICustodyHubClient>
{
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "ops-workbench");
        await base.OnConnectedAsync();
    }
}

public sealed class SignalRCustodyRealtimeNotifier : ICustodyRealtimeNotifier
{
    private readonly IHubContext<CustodyHub, ICustodyHubClient> _hubContext;

    public SignalRCustodyRealtimeNotifier(IHubContext<CustodyHub, ICustodyHubClient> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyStateChangedAsync(CustodyStateChangedNotification notification, CancellationToken ct)
    {
        return _hubContext.Clients
            .Group("ops-workbench")
            .OnCustodyStateChanged(notification);
    }
}
