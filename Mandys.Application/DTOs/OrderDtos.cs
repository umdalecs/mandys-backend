using Mandys.Domain;

namespace Mandys.Application.DTOs;

public record CreateOrderProductLineRequest(
    int ProductId,
    decimal Quantity
);

public record CreateOrderDishLineRequest(
    int DishId,
    decimal Quantity
);

public record CreateOrderComboLineRequest(
    int ComboId,
    decimal Quantity
);

public record CreateOrderRequest(
    IReadOnlyList<CreateOrderProductLineRequest>? Products = null,
    IReadOnlyList<CreateOrderDishLineRequest>? Dishes = null,
    IReadOnlyList<CreateOrderComboLineRequest>? Combos = null,
    int? CustomerId = null,
    decimal? PointsToSpend = null,
    decimal? AmountPaid = null,
    string? EmployeeDiscountCode = null
);

public record PayOrderRequest(
    decimal? AmountPaid = null
);

public record OrderProductLineResponse(
    int ProductId,
    string Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Subtotal
);

public record OrderDishLineResponse(
    int DishId,
    string Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    IReadOnlyList<OrderProductLineResponse> Products
);

public record OrderComboLineResponse(
    int ComboId,
    string Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    IReadOnlyList<OrderDishLineResponse> Dishes,
    IReadOnlyList<OrderProductLineResponse> Products
);

public record OrderResponse(
    int Id,
    int BranchId,
    string BranchName,
    int CreatedByUserId,
    string CreatedByUserName,
    string CreatedByRole,
    int? CustomerId,
    string? CustomerName,
    string Status,
    bool IsDelayed,
    DateTime? CompletedAt,
    decimal SubtotalAmount,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal PointsSpent,
    decimal TotalAmount,
    decimal PointsEarned,
    decimal? AmountPaid,
    decimal? ChangeAmount,
    IReadOnlyList<OrderProductLineResponse> Products,
    IReadOnlyList<OrderDishLineResponse> Dishes,
    IReadOnlyList<OrderComboLineResponse> Combos,
    DateTime CreatedAt
);

public record PagedOrdersResponse(
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    IReadOnlyList<OrderResponse> Items
);

public static class OrderDtoMapper
{
    public static OrderResponse ToResponse(this Order order) =>
        new(
            order.Id,
            order.Branch.Id,
            order.Branch.Name,
            order.CreatedByUser.ID,
            FormatFullName(order.CreatedByUser),
            order.CreatedByUser.Role,
            order.Customer?.ID,
            order.Customer is not null ? FormatFullName(order.Customer) : null,
            order.Status,
            order.IsDelayed,
            order.CompletedAt,
            order.SubtotalAmount,
            order.DiscountPercentage,
            order.DiscountAmount,
            order.PointsSpent,
            order.TotalAmount,
            order.PointsEarned,
            order.AmountPaid,
            order.ChangeAmount,
            order.Products
                .Select(p => new OrderProductLineResponse(
                    p.Product.Id,
                    p.Product.Description,
                    p.Quantity,
                    p.UnitPrice,
                    p.Quantity * p.UnitPrice))
                .ToList(),
            order.Dishes
                .Select(d => ToDishLineResponse(d.Dish, d.Quantity, d.UnitPrice))
                .ToList(),
            order.Combos
                .Select(c => new OrderComboLineResponse(
                    c.Combo.Id,
                    c.Combo.Name,
                    c.Quantity,
                    c.UnitPrice,
                    c.Quantity * c.UnitPrice,
                    c.Combo.Dishes
                        .Select(d => ToDishLineResponse(d.Dish, d.Quantity, d.Dish.Price))
                        .ToList(),
                    c.Combo.Products
                        .Select(p => ToProductLineResponse(p.Product, p.Quantity))
                        .ToList()))
                .ToList(),
            order.CreatedAt);

    private static OrderProductLineResponse ToProductLineResponse(Product product, decimal quantity)
    {
        var unitPrice = product.SalePrice ?? 0m;
        return new OrderProductLineResponse(
            product.Id,
            product.Description,
            quantity,
            unitPrice,
            quantity * unitPrice);
    }

    private static OrderDishLineResponse ToDishLineResponse(Dish dish, decimal quantity, decimal unitPrice) =>
        new(
            dish.Id,
            dish.Name,
            quantity,
            unitPrice,
            quantity * unitPrice,
            dish.Recipe
                .Select(r => ToProductLineResponse(r.Product, r.Quantity))
                .ToList());

    private static string FormatFullName(User user) =>
        string.IsNullOrWhiteSpace(user.MotherLastName)
            ? $"{user.FirstName} {user.FatherLastName}"
            : $"{user.FirstName} {user.FatherLastName} {user.MotherLastName}";
}
