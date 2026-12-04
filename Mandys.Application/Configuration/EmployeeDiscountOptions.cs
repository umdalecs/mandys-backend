namespace Mandys.Application.Configuration;

/// <summary>
/// Employee discount settings bound from the "EmployeeDiscount" configuration section
/// (appsettings.json or environment variables such as
/// <c>EmployeeDiscount__DiscountPercentage</c>).
/// </summary>
public class EmployeeDiscountOptions
{
    public const string SectionName = "EmployeeDiscount";

    /// <summary>
    /// Percentage discount applied to the order subtotal when a valid employee
    /// discount code is provided (e.g. 15 = 15%). Defaults to 15.
    /// </summary>
    public decimal DiscountPercentage { get; set; } = 15m;
}
