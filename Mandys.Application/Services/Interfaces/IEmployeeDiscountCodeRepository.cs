using Mandys.Domain;

namespace Mandys.Application.Services.Interfaces;

public interface IEmployeeDiscountCodeRepository
{
    Task<EmployeeDiscountCode?> GetActiveAsync(CancellationToken ct = default);

    Task<EmployeeDiscountCode> RotateAsync(string newCode, DateTime expiresAt, CancellationToken ct = default);
}
