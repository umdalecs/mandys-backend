using Mandys.Application.DTOs;

namespace Mandys.Application.Services.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> CreateOrderAsync(
        int branchId,
        int userId,
        string userRole,
        int? userBranchId,
        CreateOrderRequest request);

    Task<OrderResponse> PayOrderAsync(
        int orderId,
        int cashierUserId,
        string userRole,
        int? userBranchId,
        PayOrderRequest request);

    Task<PagedOrdersResponse> GetOrdersAsync(
        int? branchId,
        int userId,
        string userRole,
        int? userBranchId,
        string? status,
        int page,
        int pageSize,
        string? orderBy,
        bool? isDelayed = null);

    Task<OrderResponse> GetOrderByIdAsync(
        int? branchId,
        int orderId,
        int userId,
        string userRole,
        int? userBranchId);

    Task<OrderResponse> MarkOrderCompletedAsync(
        int orderId,
        string userRole,
        int? userBranchId);

    Task<OrderResponse> MarkOrderUncompletedAsync(
        int orderId,
        string userRole,
        int? userBranchId);

    Task<OrderResponse> MarkOrderDelayedAsync(
        int orderId,
        string userRole,
        int? userBranchId);

    Task CancelOrderAsync(
        int orderId,
        string userRole,
        int? userBranchId);
}
