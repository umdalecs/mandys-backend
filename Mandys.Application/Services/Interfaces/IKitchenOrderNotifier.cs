namespace Mandys.Application.Services.Interfaces;

public interface IKitchenOrderNotifier
{
    Task NotifyOrdersUpdatedAsync(int branchId);
}
