namespace Mandys.Application.Configuration;

/// <summary>
/// Cash register settings bound from the "CashRegister" configuration section
/// (appsettings.json or environment variables such as
/// <c>CashRegister__BaseBalance</c>).
/// </summary>
public class CashRegisterOptions
{
    public const string SectionName = "CashRegister";

    /// <summary>
    /// Base cash float expected in each cash register before sales.
    /// Added to the unreconciled orders sum when creating a reconciliation.
    /// Defaults to 200.
    /// </summary>
    public decimal BaseBalance { get; set; } = 200m;
}
