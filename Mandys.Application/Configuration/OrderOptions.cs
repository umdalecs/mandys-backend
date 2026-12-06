using Mandys.Domain;

namespace Mandys.Application.Configuration;

/// <summary>
/// Order settings bound from the "Orders" configuration section
/// (appsettings.json or environment variables such as
/// <c>Orders__UncompleteWindowMinutes</c>).
/// </summary>
public class OrderOptions
{
    public const string SectionName = "Orders";

    /// <summary>
    /// Grace period in minutes after an order is marked as Ready during which
    /// a kitchen chief can revert it back to InPreparation.
    /// Ready orders become eligible for cash register reconciliation once this window elapses.
    /// Defaults to 5.
    /// </summary>
    public int UncompleteWindowMinutes { get; set; } = Order.DefaultUncompleteWindowMinutes;
}
