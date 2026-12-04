using Mandys.Application.DTOs;

namespace Mandys.Application.Services.Interfaces;

public interface IEmployeeDiscountService
{
    Task<EmployeeDiscountCodeResponse> GetCurrentCodeAsync(CancellationToken ct = default);

    Task<EmployeeDiscountCodeResponse> RotateCodeAsync(CancellationToken ct = default);

    Task<decimal> ValidateAndGetDiscountPercentageAsync(string code, CancellationToken ct = default);

    Task EnsureValidCodeAsync(CancellationToken ct = default);
}
