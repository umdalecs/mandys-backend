using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Mappers;
using Mandys.Infrastructure.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace Mandys.Infrastructure.Persistence.Repositories;

public class CashRegisterReconciliationRepository(ApplicationDbContext db) : ICashRegisterReconciliationRepository
{
    public async Task<(int UnreconciledOrdersCount, decimal UnreconciledAmount)> GetUnreconciledSummaryAsync(
        int branchId,
        int userId,
        DateTime eligibleCompletedAtMax,
        TimeSpan uncompleteWindow)
    {
        var lastReconciliationAt = await GetLatestReconciliationAtAsync(branchId, userId);
        var query = BuildUnreconciledSalesQuery(
            branchId,
            userId,
            lastReconciliationAt,
            eligibleCompletedAtMax,
            uncompleteWindow);

        var count = await query.CountAsync();
        if (count == 0)
        {
            return (0, 0m);
        }

        var total = await query.SumAsync(t => (decimal?)t.Amount);
        return (count, Math.Round(total ?? 0m, 2, MidpointRounding.AwayFromZero));
    }

    public async Task<(int UnreconciledOrdersCount, DateTime? LastReconciliationAt)> GetUnreconciledStatusAsync(
        int branchId,
        int userId,
        DateTime eligibleCompletedAtMax,
        TimeSpan uncompleteWindow)
    {
        var lastReconciliationAt = await GetLatestReconciliationAtAsync(branchId, userId);
        var count = await BuildUnreconciledSalesQuery(
            branchId,
            userId,
            lastReconciliationAt,
            eligibleCompletedAtMax,
            uncompleteWindow).CountAsync();

        return (count, lastReconciliationAt);
    }

    public async Task<CashRegisterReconciliation?> GetByIdAsync(int id)
    {
        var record = await db.CashRegisterReconciliations
            .AsNoTracking()
            .Include(r => r.Branch)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);

        return record?.ToDomain();
    }

    public Task<DateTime?> GetLatestReconciliationAtByBranchAsync(int branchId) =>
        db.CashRegisterReconciliations
            .AsNoTracking()
            .Where(r => r.BranchId == branchId)
            .MaxAsync(r => (DateTime?)r.CreatedAt);

    public async Task<CashRegisterReconciliation> AddAsync(CashRegisterReconciliation reconciliation)
    {
        var record = reconciliation.ToRecord();
        db.CashRegisterReconciliations.Add(record);
        await db.SaveChangesAsync();

        var saved = await db.CashRegisterReconciliations
            .AsNoTracking()
            .Include(r => r.Branch)
            .Include(r => r.User)
            .FirstAsync(r => r.Id == record.Id);

        return saved.ToDomain();
    }

    public async Task<CashRegisterReconciliation> ReconcileWithAdjustmentAsync(
        CashRegisterReconciliation reconciliation,
        CashRegisterTransaction adjustmentTransaction)
    {
        var record = await db.CashRegisterReconciliations
            .Include(r => r.Branch)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == reconciliation.Id);

        if (record is null)
        {
            throw ServiceException.NotFound($"No se encontró el cuadre de caja con ID '{reconciliation.Id}'.");
        }

        var adjustmentRecord = adjustmentTransaction.ToRecord();
        db.CashRegisterTransactions.Add(adjustmentRecord);

        record.Status = reconciliation.Status;
        record.Reason = reconciliation.Reason;
        record.ResolvedByUserId = reconciliation.ResolvedByUserId;
        record.ResolvedAt = reconciliation.ResolvedAt;
        record.AdjustmentTransaction = adjustmentRecord;

        await db.SaveChangesAsync();

        return record.ToDomain();
    }

    public Task<DateTime?> GetLatestReconciliationAtAsync(int branchId, int userId) =>
        db.CashRegisterReconciliations
            .AsNoTracking()
            .Where(r => r.BranchId == branchId && r.UserId == userId)
            .MaxAsync(r => (DateTime?)r.CreatedAt);

    private IQueryable<CashRegisterTransactionRecord> BuildUnreconciledSalesQuery(
        int branchId,
        int userId,
        DateTime? lastReconciliationAt,
        DateTime eligibleCompletedAtMax,
        TimeSpan uncompleteWindow)
    {
        var query = db.CashRegisterTransactions
            .AsNoTracking()
            .Where(t =>
                t.BranchId == branchId &&
                t.UserId == userId &&
                t.Type == CashRegisterTransactionTypes.Sale &&
                t.OrderId != null &&
                t.Order != null &&
                t.Order.Status == OrderStatuses.Ready &&
                t.Order.CompletedAt != null &&
                t.Order.CompletedAt <= eligibleCompletedAtMax);

        if (lastReconciliationAt.HasValue)
        {
            var previousCutoff = lastReconciliationAt.Value - uncompleteWindow;
            query = query.Where(t => t.Order!.CompletedAt > previousCutoff);
        }

        return query;
    }
}
