using Mandys.Application.DTOs;

namespace Mandys.Application.Services.Interfaces;

public interface ICashRegisterService
{
    Task<IReadOnlyList<CashRegisterResponse>> GetBranchCashRegistersAsync(
        int branchId,
        string requesterRole,
        int? requesterBranchId);

    Task<CashRegisterReconciliationStatusResponse> GetReconciliationStatusAsync(
        int branchId,
        int userId,
        string requesterRole,
        int? requesterBranchId);

    Task<CashRegisterReconciliationResponse> CreateReconciliationAsync(
        int branchId,
        int userId,
        CreateCashRegisterReconciliationRequest request,
        int requesterId,
        string requesterRole,
        int? requesterBranchId);

    Task<CashRegisterReconciliationResponse> ReconcileDiscrepancyAsync(
        int branchId,
        int userId,
        int reconciliationId,
        ReconcileCashRegisterReasonRequest request,
        int requesterId,
        string requesterRole,
        int? requesterBranchId);
}
