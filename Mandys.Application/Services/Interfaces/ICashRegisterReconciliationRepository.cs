using Mandys.Domain;

namespace Mandys.Application.Services.Interfaces;

public interface ICashRegisterReconciliationRepository
{
    Task<(int UnreconciledOrdersCount, decimal UnreconciledAmount)> GetUnreconciledSummaryAsync(
        int branchId,
        int userId,
        DateTime eligibleCompletedAtMax,
        TimeSpan uncompleteWindow);

    Task<(int UnreconciledOrdersCount, DateTime? LastReconciliationAt)> GetUnreconciledStatusAsync(
        int branchId,
        int userId,
        DateTime eligibleCompletedAtMax,
        TimeSpan uncompleteWindow);

    Task<CashRegisterReconciliation?> GetByIdAsync(int id);

    Task<DateTime?> GetLatestReconciliationAtByBranchAsync(int branchId);

    Task<DateTime?> GetLatestReconciliationAtAsync(int branchId, int userId);

    Task<CashRegisterReconciliation> AddAsync(CashRegisterReconciliation reconciliation);

    Task<CashRegisterReconciliation> ReconcileWithAdjustmentAsync(
        CashRegisterReconciliation reconciliation,
        CashRegisterTransaction adjustmentTransaction);
}
