using Mandys.Application.Configuration;
using Mandys.Application.DTOs;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Microsoft.Extensions.Options;

namespace Mandys.Application.Services.Implementations;

public class CashRegisterService(
    ICashRegisterReconciliationRepository cashRegisterReconciliations,
    IOrderRepository orders,
    IBranchRepository branches,
    IUserRepository users,
    IOptions<CashRegisterOptions> cashRegisterOptions,
    IOptions<OrderOptions> orderOptions) : ICashRegisterService
{
    public async Task<IReadOnlyList<CashRegisterResponse>> GetBranchCashRegistersAsync(
        int branchId,
        string requesterRole,
        int? requesterBranchId)
    {
        EnsureBranchAccess(branchId, requesterRole, requesterBranchId);

        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no tiene cajas registradoras.");
        }

        var cashiers = await users.GetByBranchAndRoleAsync(branchId, Roles.Cashier);
        return cashiers
            .Select(u => new CashRegisterResponse(u.ID, CashRegisterDtoMapper.FormatFullName(u)))
            .ToList();
    }

    public async Task<CashRegisterReconciliationStatusResponse> GetReconciliationStatusAsync(
        int branchId,
        int userId,
        string requesterRole,
        int? requesterBranchId)
    {
        EnsureBranchAccess(branchId, requesterRole, requesterBranchId);

        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no tiene cajas registradoras.");
        }

        var user = await users.GetByIdAsync(userId);
        if (user is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{userId}'.");
        }

        if (!string.Equals(user.Role, Roles.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.BadRequest($"El usuario con ID '{userId}' no tiene rol de cajero.");
        }

        if (user.BranchId != branchId)
        {
            throw ServiceException.BadRequest($"El cajero con ID '{userId}' no pertenece a la sucursal con ID '{branchId}'.");
        }

        var uncompleteWindow = GetUncompleteWindow();
        var eligibleCompletedAtMax = DateTime.UtcNow - uncompleteWindow;
        var (unreconciledOrdersCount, lastReconciliationAt) =
            await cashRegisterReconciliations.GetUnreconciledStatusAsync(
                branchId,
                userId,
                eligibleCompletedAtMax,
                uncompleteWindow);

        return new CashRegisterReconciliationStatusResponse(
            branchId,
            userId,
            unreconciledOrdersCount > 0,
            unreconciledOrdersCount,
            lastReconciliationAt);
    }

    public async Task<PagedOrdersResponse> GetCashRegisterOrdersAsync(
        int branchId,
        int userId,
        string requesterRole,
        int? requesterBranchId,
        string? status,
        int page,
        int pageSize,
        string? orderBy)
    {
        EnsureBranchAccess(branchId, requesterRole, requesterBranchId);

        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no tiene cajas registradoras.");
        }

        var user = await users.GetByIdAsync(userId);
        if (user is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{userId}'.");
        }

        if (!string.Equals(user.Role, Roles.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.BadRequest($"El usuario con ID '{userId}' no tiene rol de cajero.");
        }

        if (user.BranchId != branchId)
        {
            throw ServiceException.BadRequest($"El cajero con ID '{userId}' no pertenece a la sucursal con ID '{branchId}'.");
        }

        if (!string.IsNullOrWhiteSpace(status) && !OrderStatuses.IsValid(status))
        {
            throw ServiceException.BadRequest(
                $"El estatus '{status}' no es válido. Valores permitidos: {string.Join(", ", OrderStatuses.All)}.");
        }

        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var effectiveStatus = status;
        DateTime? completedAtMax = null;
        if (string.Equals(requesterRole, Roles.BranchChief, StringComparison.OrdinalIgnoreCase))
        {
            var lastReconciliationAt = await cashRegisterReconciliations.GetLatestReconciliationAtAsync(branchId, userId);
            if (!lastReconciliationAt.HasValue)
            {
                return new PagedOrdersResponse(0, page, pageSize, 0, []);
            }

            completedAtMax = lastReconciliationAt.Value - GetUncompleteWindow();
            effectiveStatus = OrderStatuses.Ready;
        }

        var (totalCount, items) = await orders.SearchAsync(
            branchId: branchId,
            createdByUserId: null,
            status: effectiveStatus,
            page: page,
            pageSize: pageSize,
            orderBy: orderBy,
            completedAtMax: completedAtMax,
            paidByCashRegisterUserId: userId);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedOrdersResponse(
            totalCount,
            page,
            pageSize,
            totalPages,
            items.Select(o => o.ToResponse()).ToList());
    }

    public async Task<CashRegisterReconciliationResponse> CreateReconciliationAsync(
        int branchId,
        int userId,
        CreateCashRegisterReconciliationRequest request,
        int requesterId,
        string requesterRole,
        int? requesterBranchId)
    {
        EnsureReconciliationAccess(branchId, requesterRole, requesterBranchId);

        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no tiene cajas registradoras.");
        }

        var user = await users.GetByIdAsync(userId);
        if (user is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{userId}'.");
        }

        if (!string.Equals(user.Role, Roles.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.BadRequest($"El usuario con ID '{userId}' no tiene rol de cajero.");
        }

        if (user.BranchId != branchId)
        {
            throw ServiceException.BadRequest($"El cajero con ID '{userId}' no pertenece a la sucursal con ID '{branchId}'.");
        }

        var uncompleteWindow = GetUncompleteWindow();
        var eligibleCompletedAtMax = DateTime.UtcNow - uncompleteWindow;
        var (unreconciledOrdersCount, unreconciledAmount) =
            await cashRegisterReconciliations.GetUnreconciledSummaryAsync(
                branchId,
                userId,
                eligibleCompletedAtMax,
                uncompleteWindow);

        if (unreconciledOrdersCount == 0)
        {
            throw ServiceException.BadRequest(
                "No hay órdenes pendientes por reconciliar para este cajero.");
        }

        var baseBalance = cashRegisterOptions.Value.BaseBalance;
        if (baseBalance < 0)
        {
            throw ServiceException.BadRequest(
                "El balance base configurado para la caja no puede ser negativo.");
        }

        var expectedBalance = Math.Round(
            unreconciledAmount + baseBalance,
            2,
            MidpointRounding.AwayFromZero);

        var reconciliation = new CashRegisterReconciliation(
            id: 0,
            branch: branch,
            user: user,
            performedByUserId: requesterId,
            expectedAmount: expectedBalance,
            countedAmount: request.CountedAmount);

        var saved = await cashRegisterReconciliations.AddAsync(reconciliation);
        return saved.ToResponse();
    }

    public async Task<CashRegisterReconciliationResponse> ReconcileDiscrepancyAsync(
        int branchId,
        int userId,
        int reconciliationId,
        ReconcileCashRegisterReasonRequest request,
        int requesterId,
        string requesterRole,
        int? requesterBranchId)
    {
        EnsureReconciliationAccess(branchId, requesterRole, requesterBranchId);

        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no tiene cajas registradoras.");
        }

        var reconciliation = await cashRegisterReconciliations.GetByIdAsync(reconciliationId);
        if (reconciliation is null ||
            reconciliation.Branch.Id != branchId ||
            reconciliation.User.ID != userId)
        {
            throw ServiceException.NotFound(
                $"No se encontró el cuadre de caja con ID '{reconciliationId}' para el cajero '{userId}' en la sucursal '{branchId}'.");
        }

        if (!reconciliation.HasDiscrepancy)
        {
            throw ServiceException.BadRequest("Este cuadre de caja no tiene discrepancias por conciliar.");
        }

        if (!string.Equals(reconciliation.Status, CashRegisterReconciliationStatuses.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.Conflict("Este cuadre de caja ya fue conciliado.");
        }

        reconciliation.Reconcile(request.Reason, requesterId);

        var adjustmentNotes = reconciliation.Reason!.Length > 255
            ? reconciliation.Reason[..255]
            : reconciliation.Reason;

        var adjustmentTransaction = new CashRegisterTransaction(
            id: 0,
            branch: reconciliation.Branch,
            user: reconciliation.User,
            type: CashRegisterTransactionTypes.Adjustment,
            amount: reconciliation.Discrepancy,
            notes: adjustmentNotes);

        var updated = await cashRegisterReconciliations.ReconcileWithAdjustmentAsync(
            reconciliation,
            adjustmentTransaction);

        return updated.ToResponse();
    }

    private TimeSpan GetUncompleteWindow()
    {
        var minutes = orderOptions.Value.UncompleteWindowMinutes;
        if (minutes < 0)
        {
            throw ServiceException.BadRequest(
                "El tiempo de gracia configurado para revertir pedidos no puede ser negativo.");
        }

        return TimeSpan.FromMinutes(minutes);
    }

    private static void EnsureReconciliationAccess(
        int branchId,
        string requesterRole,
        int? requesterBranchId)
    {
        if (string.Equals(requesterRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(requesterRole, Roles.BranchChief, StringComparison.OrdinalIgnoreCase))
        {
            if (!requesterBranchId.HasValue || requesterBranchId.Value != branchId)
            {
                throw ServiceException.BadRequest("Solo puedes realizar cuadres de caja en tu propia sucursal.");
            }

            return;
        }

        throw ServiceException.BadRequest("No tienes permisos para realizar cuadres de caja.");
    }

    private static void EnsureBranchAccess(
        int branchId,
        string requesterRole,
        int? requesterBranchId)
    {
        if (string.Equals(requesterRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(requesterRole, Roles.OpChief, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(requesterRole, Roles.BranchChief, StringComparison.OrdinalIgnoreCase))
        {
            if (!requesterBranchId.HasValue || requesterBranchId.Value != branchId)
            {
                throw ServiceException.BadRequest("Solo puedes consultar cajas de tu propia sucursal.");
            }

            return;
        }

        throw ServiceException.BadRequest("No tienes permisos para consultar las cajas de la sucursal.");
    }
}
