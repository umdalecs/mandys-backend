using Mandys.Application.Configuration;
using Mandys.Application.DTOs;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Microsoft.Extensions.Options;

namespace Mandys.Application.Services.Implementations;

public class EmployeeDiscountService(
    IEmployeeDiscountCodeRepository repository,
    IOptions<EmployeeDiscountOptions> options) : IEmployeeDiscountService
{
    private static readonly SemaphoreSlim RotationLock = new(1, 1);

    public async Task<EmployeeDiscountCodeResponse> GetCurrentCodeAsync(CancellationToken ct = default)
    {
        var discountPercentage = ResolveDiscountPercentage();
        var active = await GetOrRotateActiveAsync(ct);
        return active.ToResponse(discountPercentage);
    }

    public async Task<EmployeeDiscountCodeResponse> RotateCodeAsync(CancellationToken ct = default)
    {
        var discountPercentage = ResolveDiscountPercentage();

        await RotationLock.WaitAsync(ct);
        try
        {
            var current = await repository.GetActiveAsync(ct);
            var now = DateTime.UtcNow;
            var newCode = EmployeeDiscountCode.GenerateCode(current?.Code);
            var rotated = await repository.RotateAsync(
                newCode,
                now.AddDays(EmployeeDiscountCode.ValidityDays),
                ct);

            return rotated.ToResponse(discountPercentage);
        }
        finally
        {
            RotationLock.Release();
        }
    }

    public async Task<decimal> ValidateAndGetDiscountPercentageAsync(string code, CancellationToken ct = default)
    {
        var discountPercentage = ResolveDiscountPercentage();
        var active = await GetOrRotateActiveAsync(ct);

        if (!active.Matches(code))
        {
            throw ServiceException.BadRequest(
                "El código de descuento de empleado no es válido o ha expirado.");
        }

        return discountPercentage;
    }

    public async Task EnsureValidCodeAsync(CancellationToken ct = default)
    {
        await GetOrRotateActiveAsync(ct);
    }

    private async Task<EmployeeDiscountCode> GetOrRotateActiveAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var current = await repository.GetActiveAsync(ct);
        if (current is not null && !current.IsExpired(now))
        {
            return current;
        }

        await RotationLock.WaitAsync(ct);
        try
        {
            now = DateTime.UtcNow;
            current = await repository.GetActiveAsync(ct);
            if (current is not null && !current.IsExpired(now))
            {
                return current;
            }

            var newCode = EmployeeDiscountCode.GenerateCode(current?.Code);
            return await repository.RotateAsync(
                newCode,
                now.AddDays(EmployeeDiscountCode.ValidityDays),
                ct);
        }
        finally
        {
            RotationLock.Release();
        }
    }

    private decimal ResolveDiscountPercentage()
    {
        var percentage = Math.Round(options.Value.DiscountPercentage, 2, MidpointRounding.AwayFromZero);
        if (percentage < 0m || percentage > 100m)
        {
            throw ServiceException.BadRequest(
                "El porcentaje de descuento de empleado configurado debe estar entre 0 y 100.");
        }

        return percentage;
    }
}
