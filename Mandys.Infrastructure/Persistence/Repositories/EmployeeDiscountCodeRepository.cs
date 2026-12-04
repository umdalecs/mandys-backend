using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Mappers;
using Mandys.Infrastructure.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace Mandys.Infrastructure.Persistence.Repositories;

public class EmployeeDiscountCodeRepository(ApplicationDbContext db) : IEmployeeDiscountCodeRepository
{
    public async Task<EmployeeDiscountCode?> GetActiveAsync(CancellationToken ct = default)
    {
        var record = await db.EmployeeDiscountCodes
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

        return record?.ToDomain();
    }

    public async Task<EmployeeDiscountCode> RotateAsync(
        string newCode,
        DateTime expiresAt,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var activeRecords = await db.EmployeeDiscountCodes.ToListAsync(ct);
        if (activeRecords.Count > 0)
        {
            db.EmployeeDiscountCodes.RemoveRange(activeRecords);
        }

        var newRecord = new EmployeeDiscountCodeRecord
        {
            Code = newCode.Trim().ToUpperInvariant(),
            ExpiresAt = expiresAt,
        };

        db.EmployeeDiscountCodes.Add(newRecord);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return newRecord.ToDomain();
    }
}
