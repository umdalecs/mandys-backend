namespace Mandys.Domain;

public static class OrderStatuses
{
    public const string PendingPayment = "pendiente de pago";
    public const string InPreparation = "en preparación";
    public const string Ready = "preparado";

    public static readonly IReadOnlyList<string> All = [PendingPayment, InPreparation, Ready];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        All.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string status) =>
        All.First(s => string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase));
}

public class Order
{
    public const int DefaultUncompleteWindowMinutes = 5;

    public int Id { get; private set; }
    public Branch Branch { get; private set; }
    public User CreatedByUser { get; private set; }
    public User? Customer { get; private set; }
    public string Status { get; private set; }
    public bool IsDelayed { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountPercentage { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal PointsSpent { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PointsEarned { get; private set; }
    public decimal? AmountPaid { get; private set; }
    public decimal? ChangeAmount { get; private set; }
    public IReadOnlyList<OrderProduct> Products { get; private set; }
    public IReadOnlyList<OrderDish> Dishes { get; private set; }
    public IReadOnlyList<OrderCombo> Combos { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Order(
        int id,
        Branch branch,
        User createdByUser,
        IEnumerable<OrderProduct>? products = null,
        IEnumerable<OrderDish>? dishes = null,
        IEnumerable<OrderCombo>? combos = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        User? customer = null,
        decimal pointsEarned = 0m,
        decimal pointsSpent = 0m,
        string status = OrderStatuses.InPreparation,
        DateTime? completedAt = null,
        decimal? amountPaid = null,
        decimal? changeAmount = null,
        decimal discountPercentage = 0m,
        decimal? discountAmount = null,
        bool isDelayed = false)
    {
        ArgumentNullException.ThrowIfNull(branch);
        ArgumentNullException.ThrowIfNull(createdByUser);

        if (branch.Id <= 0)
        {
            throw new ArgumentException("Branch id must be positive.", nameof(branch));
        }

        if (branch.WarehouseOnly)
        {
            throw new ArgumentException("Warehouse-only branches cannot accept orders.", nameof(branch));
        }

        if (createdByUser.ID <= 0)
        {
            throw new ArgumentException("User id must be positive.", nameof(createdByUser));
        }

        if (customer is not null)
        {
            if (customer.ID <= 0)
            {
                throw new ArgumentException("Customer id must be positive.", nameof(customer));
            }

            if (!string.Equals(customer.Role, Roles.Customer, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Assigned customer must have the customer role.", nameof(customer));
            }
        }

        if (pointsEarned < 0)
        {
            throw new ArgumentException("PointsEarned cannot be negative.", nameof(pointsEarned));
        }

        if (customer is null && pointsEarned > 0)
        {
            throw new ArgumentException("Cannot award points without an associated customer.", nameof(pointsEarned));
        }

        if (pointsSpent < 0)
        {
            throw new ArgumentException("PointsSpent cannot be negative.", nameof(pointsSpent));
        }

        if (customer is null && pointsSpent > 0)
        {
            throw new ArgumentException("Cannot spend points without an associated customer.", nameof(pointsSpent));
        }

        if (!OrderStatuses.IsValid(status))
        {
            throw new ArgumentException($"Invalid order status '{status}'.", nameof(status));
        }

        var normalizedStatus = OrderStatuses.Normalize(status);

        var productList = (products ?? []).ToList();
        var dishList = (dishes ?? []).ToList();
        var comboList = (combos ?? []).ToList();

        if (productList.Count == 0 && dishList.Count == 0 && comboList.Count == 0)
        {
            throw new ArgumentException("Order must contain at least one product, dish, or combo.");
        }

        var subtotalAmount =
            productList.Sum(p => p.Quantity * p.UnitPrice) +
            dishList.Sum(d => d.Quantity * d.UnitPrice) +
            comboList.Sum(c => c.Quantity * c.UnitPrice);

        var normalizedDiscountPercentage = Math.Round(discountPercentage, 2, MidpointRounding.AwayFromZero);
        if (normalizedDiscountPercentage < 0m || normalizedDiscountPercentage > 100m)
        {
            throw new ArgumentException("DiscountPercentage must be between 0 and 100.", nameof(discountPercentage));
        }

        var normalizedDiscountAmount = discountAmount.HasValue
            ? Math.Round(discountAmount.Value, 2, MidpointRounding.AwayFromZero)
            : Math.Round(subtotalAmount * (normalizedDiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero);

        if (normalizedDiscountAmount < 0m || normalizedDiscountAmount > subtotalAmount)
        {
            throw new ArgumentException("DiscountAmount must be between 0 and the order subtotal.", nameof(discountAmount));
        }

        var subtotalAfterDiscount = subtotalAmount - normalizedDiscountAmount;

        var normalizedPointsSpent = Math.Round(pointsSpent, 2, MidpointRounding.AwayFromZero);
        if (normalizedPointsSpent > subtotalAfterDiscount)
        {
            throw new ArgumentException("PointsSpent cannot exceed the discounted order subtotal.", nameof(pointsSpent));
        }

        var totalAmount = subtotalAfterDiscount - normalizedPointsSpent;

        decimal? normalizedAmountPaid = null;
        decimal? normalizedChangeAmount = null;
        if (normalizedStatus == OrderStatuses.PendingPayment)
        {
            if (amountPaid.HasValue || changeAmount.HasValue)
            {
                throw new ArgumentException("Pending payment orders cannot include AmountPaid or ChangeAmount.");
            }

            if (pointsEarned > 0)
            {
                throw new ArgumentException("Pending payment orders cannot have PointsEarned.", nameof(pointsEarned));
            }
        }
        else if (amountPaid.HasValue)
        {
            normalizedAmountPaid = Math.Round(amountPaid.Value, 2, MidpointRounding.AwayFromZero);
            if (normalizedAmountPaid < totalAmount)
            {
                throw new ArgumentException("AmountPaid cannot be less than the order total.", nameof(amountPaid));
            }

            var expectedChange = Math.Round(normalizedAmountPaid.Value - totalAmount, 2, MidpointRounding.AwayFromZero);
            if (changeAmount.HasValue)
            {
                var roundedChange = Math.Round(changeAmount.Value, 2, MidpointRounding.AwayFromZero);
                if (roundedChange != expectedChange)
                {
                    throw new ArgumentException("ChangeAmount must equal AmountPaid minus TotalAmount.", nameof(changeAmount));
                }
            }

            normalizedChangeAmount = expectedChange;
        }
        else if (changeAmount.HasValue)
        {
            throw new ArgumentException("ChangeAmount cannot be set without AmountPaid.", nameof(changeAmount));
        }

        Id = id;
        Branch = branch;
        CreatedByUser = createdByUser;
        Customer = customer;
        Status = normalizedStatus;
        IsDelayed = isDelayed;
        CompletedAt = normalizedStatus == OrderStatuses.Ready ? completedAt : null;
        Products = productList;
        Dishes = dishList;
        Combos = comboList;
        SubtotalAmount = subtotalAmount;
        DiscountPercentage = normalizedDiscountPercentage;
        DiscountAmount = normalizedDiscountAmount;
        PointsSpent = normalizedPointsSpent;
        TotalAmount = totalAmount;
        PointsEarned = Math.Round(pointsEarned, 2, MidpointRounding.AwayFromZero);
        AmountPaid = normalizedAmountPaid;
        ChangeAmount = normalizedChangeAmount;
        CreatedAt = createdAt ?? DateTime.UtcNow;
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public void MarkAsPaid(decimal amountPaid, decimal pointsEarned = 0m)
    {
        if (Status != OrderStatuses.PendingPayment)
        {
            throw new InvalidOperationException("Only orders pending payment can be paid.");
        }

        if (pointsEarned < 0)
        {
            throw new ArgumentException("PointsEarned cannot be negative.", nameof(pointsEarned));
        }

        if (Customer is null && pointsEarned > 0)
        {
            throw new ArgumentException("Cannot award points without an associated customer.", nameof(pointsEarned));
        }

        var normalizedAmountPaid = Math.Round(amountPaid, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmountPaid < TotalAmount)
        {
            throw new ArgumentException("AmountPaid cannot be less than the order total.", nameof(amountPaid));
        }

        AmountPaid = normalizedAmountPaid;
        ChangeAmount = Math.Round(normalizedAmountPaid - TotalAmount, 2, MidpointRounding.AwayFromZero);
        PointsEarned = Math.Round(pointsEarned, 2, MidpointRounding.AwayFromZero);
        Status = OrderStatuses.InPreparation;
    }

    public void MarkAsDelayed()
    {
        if (Status != OrderStatuses.InPreparation)
        {
            throw new InvalidOperationException("Only orders in preparation can be marked as delayed.");
        }

        IsDelayed = true;
    }

    public void MarkAsCompleted(DateTime? now = null)
    {
        if (Status != OrderStatuses.InPreparation)
        {
            throw new InvalidOperationException("Only orders in preparation can be marked as ready.");
        }

        Status = OrderStatuses.Ready;
        CompletedAt = now ?? DateTime.UtcNow;
    }

    public void MarkAsUncompleted(DateTime? now = null, int uncompleteWindowMinutes = DefaultUncompleteWindowMinutes)
    {
        if (Status != OrderStatuses.Ready)
        {
            throw new InvalidOperationException("Order is already in preparation.");
        }

        if (uncompleteWindowMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(uncompleteWindowMinutes),
                "Uncomplete window minutes cannot be negative.");
        }

        var current = now ?? DateTime.UtcNow;
        if (!CompletedAt.HasValue || current - CompletedAt.Value > TimeSpan.FromMinutes(uncompleteWindowMinutes))
        {
            throw new InvalidOperationException(
                $"Order can only be reverted within {uncompleteWindowMinutes} minutes of completion.");
        }

        Status = OrderStatuses.InPreparation;
        CompletedAt = null;
    }

    public static decimal CalculatePoints(decimal totalAmount, decimal pointsPercentage)
    {
        if (pointsPercentage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pointsPercentage),
                "Points percentage cannot be negative.");
        }

        if (totalAmount <= 0 || pointsPercentage == 0)
        {
            return 0m;
        }

        return Math.Round(totalAmount * (pointsPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}

public class OrderProduct
{
    public Product Product { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public OrderProduct(Product product, decimal quantity, decimal unitPrice)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.Id <= 0)
        {
            throw new ArgumentException("Product id must be positive.", nameof(product));
        }

        if (product.IsSupply)
        {
            throw new ArgumentException($"Supply product '{product.Description}' cannot be sold in an order.", nameof(product));
        }

        if (quantity <= 0 || !decimal.IsInteger(quantity))
        {
            throw new ArgumentException("Product quantity in an order must be a positive whole number.", nameof(quantity));
        }

        if (unitPrice < 0)
        {
            throw new ArgumentException("UnitPrice must be non-negative.", nameof(unitPrice));
        }

        Product = product;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public class OrderDish
{
    public Dish Dish { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public OrderDish(Dish dish, decimal quantity, decimal unitPrice)
    {
        ArgumentNullException.ThrowIfNull(dish);

        if (dish.Id <= 0)
        {
            throw new ArgumentException("Dish id must be positive.", nameof(dish));
        }

        if (quantity <= 0 || !decimal.IsInteger(quantity))
        {
            throw new ArgumentException("Dish quantity in an order must be a positive whole number.", nameof(quantity));
        }

        if (unitPrice < 0)
        {
            throw new ArgumentException("UnitPrice must be non-negative.", nameof(unitPrice));
        }

        Dish = dish;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public class OrderCombo
{
    public Combo Combo { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public OrderCombo(Combo combo, decimal quantity, decimal unitPrice)
    {
        ArgumentNullException.ThrowIfNull(combo);

        if (combo.Id <= 0)
        {
            throw new ArgumentException("Combo id must be positive.", nameof(combo));
        }

        if (quantity <= 0 || !decimal.IsInteger(quantity))
        {
            throw new ArgumentException("Combo quantity in an order must be a positive whole number.", nameof(quantity));
        }

        if (unitPrice < 0)
        {
            throw new ArgumentException("UnitPrice must be non-negative.", nameof(unitPrice));
        }

        Combo = combo;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}
