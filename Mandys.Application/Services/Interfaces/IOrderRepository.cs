using Mandys.Domain;

namespace Mandys.Application.Services.Interfaces;

public interface IOrderRepository
{
    Task<Order> CreatePendingAsync(Order order);

    Task<Order> CreateWithStockDeductionAsync(
        Order order,
        IReadOnlyList<BranchStorage> updatedStorages,
        IReadOnlyList<BranchStorageHistoryProduct> historyLines);

    Task<Order> PayWithStockDeductionAsync(
        Order order,
        User cashier,
        IReadOnlyList<BranchStorage> updatedStorages,
        IReadOnlyList<BranchStorageHistoryProduct> historyLines);

    Task<Order?> GetByIdAsync(int id);

    Task<Order?> GetByBranchAndIdAsync(int branchId, int id);

    Task<(int TotalCount, IReadOnlyList<Order> Items)> SearchAsync(
        int? branchId,
        int? createdByUserId,
        string? status,
        int page,
        int pageSize,
        string? orderBy,
        DateTime? createdAtMax = null,
        DateTime? includeCompletedSince = null,
        int? paidByCashRegisterUserId = null,
        DateTime? paidAtMax = null,
        bool? isDelayed = null);

    Task UpdateAsync(Order order);

    Task<bool> RemoveAsync(int id);
}
