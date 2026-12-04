using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Records;

namespace Mandys.Infrastructure.Persistence.Mappers;

internal static class EmployeeDiscountCodeMapper
{
    internal static EmployeeDiscountCode ToDomain(this EmployeeDiscountCodeRecord record) =>
        new(
            record.Id,
            record.Code,
            record.ExpiresAt,
            record.CreatedAt,
            record.UpdatedAt);

    internal static EmployeeDiscountCodeRecord ToRecord(this EmployeeDiscountCode discountCode) =>
        new()
        {
            Code = discountCode.Code,
            ExpiresAt = discountCode.ExpiresAt,
        };
}
