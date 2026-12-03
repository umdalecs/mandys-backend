using Mandys.Api.Hubs;
using Mandys.Application.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Mandys.Api.Services;

public class SignalRKitchenOrderNotifier(
    IHubContext<KitchenOrdersHub, IKitchenOrdersClient> hubContext) : IKitchenOrderNotifier
{
    public Task NotifyOrdersUpdatedAsync(int branchId) =>
        hubContext.Clients
            .Group(KitchenOrdersHub.BranchGroup(branchId))
            .OrdersUpdated();
}
