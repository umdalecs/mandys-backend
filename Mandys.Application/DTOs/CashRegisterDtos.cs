using Mandys.Domain;

namespace Mandys.Application.DTOs;

public record CashRegisterResponse(
    int Id,
    string FullName
);

public record CreateCashRegisterReconciliationRequest(
    decimal CountedAmount
);

public record ReconcileCashRegisterReasonRequest(
    string Reason
);

public record CashRegisterReconciliationResponse(
    int Id,
    int BranchId,
    int UserId,
    decimal ExpectedAmount,
    decimal CountedAmount,
    decimal Discrepancy,
    bool HasDiscrepancy,
    string Status,
    string? Reason,
    int? AdjustmentTransactionId,
    DateTime? ResolvedAt,
    DateTime CreatedAt
);

public record CashRegisterReconciliationStatusResponse(
    int BranchId,
    int UserId,
    bool NeedsReconciliation,
    int UnreconciledOrdersCount,
    DateTime? LastReconciliationAt
);

public static class CashRegisterDtoMapper
{
    public static CashRegisterReconciliationResponse ToResponse(this CashRegisterReconciliation reconciliation) =>
        new(
            reconciliation.Id,
            reconciliation.Branch.Id,
            reconciliation.User.ID,
            reconciliation.ExpectedAmount,
            reconciliation.CountedAmount,
            reconciliation.Discrepancy,
            reconciliation.HasDiscrepancy,
            reconciliation.Status,
            reconciliation.Reason,
            reconciliation.AdjustmentTransactionId,
            reconciliation.ResolvedAt,
            reconciliation.CreatedAt);

    public static string FormatFullName(User user) =>
        string.IsNullOrWhiteSpace(user.MotherLastName)
            ? $"{user.FirstName} {user.FatherLastName}"
            : $"{user.FirstName} {user.FatherLastName} {user.MotherLastName}";
}
