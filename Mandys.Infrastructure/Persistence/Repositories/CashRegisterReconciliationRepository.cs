using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Mandys.Infrastructure.Persistence.Repositories;

public class CashRegisterReconciliationRepository(ApplicationDbContext db) : ICashRegisterReconciliationRepository
{
    public async Task<decimal> GetBalanceAsync(int branchId, int userId)
    {
        var currentBalance = await db.CashRegisterTransactions
            .AsNoTracking()
            .Where(t => t.BranchId == branchId && t.UserId == userId)
            .SumAsync(t => (decimal?)t.Amount);

        return Math.Round(currentBalance ?? 0m, 2, MidpointRounding.AwayFromZero);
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
}
