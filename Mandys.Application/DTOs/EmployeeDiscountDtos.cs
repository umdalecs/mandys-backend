using Mandys.Domain;

namespace Mandys.Application.DTOs;

public record EmployeeDiscountCodeResponse(
    string Code,
    decimal DiscountPercentage,
    DateTime CreatedAt,
    DateTime ExpiresAt
);

public static class EmployeeDiscountDtoMapper
{
    public static EmployeeDiscountCodeResponse ToResponse(
        this EmployeeDiscountCode discountCode,
        decimal discountPercentage) =>
        new(
            discountCode.Code,
            Math.Round(discountPercentage, 2, MidpointRounding.AwayFromZero),
            discountCode.CreatedAt,
            discountCode.ExpiresAt);
}
