using Mandys.Domain;

namespace Mandys.Application.Services.Interfaces;

public interface ICashRegisterReconciliationRepository
{
    Task<decimal> GetBalanceAsync(int branchId, int userId);

    Task<CashRegisterReconciliation?> GetByIdAsync(int id);

    Task<DateTime?> GetLatestReconciliationAtByBranchAsync(int branchId);

    Task<CashRegisterReconciliation> AddAsync(CashRegisterReconciliation reconciliation);

    Task<CashRegisterReconciliation> ReconcileWithAdjustmentAsync(
        CashRegisterReconciliation reconciliation,
        CashRegisterTransaction adjustmentTransaction);
}
