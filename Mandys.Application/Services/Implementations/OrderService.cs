using Mandys.Application.Configuration;
using Mandys.Application.DTOs;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Microsoft.Extensions.Options;

namespace Mandys.Application.Services.Implementations;

public class OrderService(
    IOrderRepository orders,
    IBranchRepository branches,
    IUserRepository users,
    IProductRepository products,
    IDishRepository dishes,
    IComboRepository combos,
    IBranchStorageRepository branchStorages,
    ICashRegisterReconciliationRepository cashRegisterReconciliations,
    IEmployeeDiscountService employeeDiscountService,
    IKitchenOrderNotifier kitchenOrderNotifier,
    IOptions<LoyaltyOptions> loyaltyOptions,
    IOptions<OrderOptions> orderOptions) : IOrderService
{
    public async Task<OrderResponse> CreateOrderAsync(
        int branchId,
        int userId,
        string userRole,
        int? userBranchId,
        CreateOrderRequest request)
    {
        var branch = await branches.GetByIdAsync(branchId);
        if (branch is null)
        {
            throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId}'.");
        }

        if (branch.WarehouseOnly)
        {
            throw ServiceException.BadRequest(
                $"La sucursal '{branch.Name}' es solo de almacén y no puede recibir pedidos.");
        }

        var user = await users.GetByIdAsync(userId);
        if (user is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{userId}'.");
        }

        var isCustomer = string.Equals(userRole, Roles.Customer, StringComparison.OrdinalIgnoreCase);
        var isCashier = string.Equals(userRole, Roles.Cashier, StringComparison.OrdinalIgnoreCase);
        var isAdmin = string.Equals(userRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        if (!isCustomer && !isCashier && !isAdmin)
        {
            throw ServiceException.BadRequest("Solo los clientes, cajeros y administradores pueden crear pedidos.");
        }

        if (isCashier && (!userBranchId.HasValue || userBranchId.Value != branchId))
        {
            throw ServiceException.BadRequest(
                "Un cajero solo puede registrar pedidos en su propia sucursal asignada.");
        }

        if (isCustomer && request.AmountPaid.HasValue)
        {
            throw ServiceException.BadRequest(
                "Los clientes no pueden realizar el pago del pedido; el cobro debe realizarse en caja.");
        }

        var customer = await ResolveOrderCustomerAsync(user, userRole, request.CustomerId);

        var orderProducts = await ResolveProductLinesAsync(request.Products);
        var orderDishes = await ResolveDishLinesAsync(request.Dishes);
        var orderCombos = await ResolveComboLinesAsync(request.Combos);

        if (orderProducts.Count == 0 && orderDishes.Count == 0 && orderCombos.Count == 0)
        {
            throw ServiceException.BadRequest(
                "El pedido debe incluir al menos un producto, platillo o combo.");
        }

        var requiredByProductId = AggregateRequiredStock(orderProducts, orderDishes, orderCombos);
        var (updatedStorages, historyLines) = await PrepareStockDeductionAsync(
            branch,
            requiredByProductId,
            deduct: !isCustomer);

        var pointsToSpend = Math.Round(request.PointsToSpend ?? 0m, 2, MidpointRounding.AwayFromZero);
        if (pointsToSpend < 0)
        {
            throw ServiceException.BadRequest("Los puntos a utilizar no pueden ser negativos.");
        }

        if (pointsToSpend > 0)
        {
            if (customer is null)
            {
                throw ServiceException.BadRequest(
                    "Debe seleccionar un cliente para utilizar puntos en el pedido.");
            }

            if (pointsToSpend > customer.Points)
            {
                throw ServiceException.BadRequest(
                    $"Puntos insuficientes. El cliente tiene {customer.Points} puntos disponibles y se intentaron usar {pointsToSpend}.");
            }
        }

        var subtotalAmount =
            orderProducts.Sum(p => p.Quantity * p.UnitPrice) +
            orderDishes.Sum(d => d.Quantity * d.UnitPrice) +
            orderCombos.Sum(c => c.Quantity * c.UnitPrice);

        var discountPercentage = 0m;
        if (!string.IsNullOrWhiteSpace(request.EmployeeDiscountCode))
        {
            discountPercentage = await employeeDiscountService.ValidateAndGetDiscountPercentageAsync(
                request.EmployeeDiscountCode);
        }

        var discountAmount = Math.Round(
            subtotalAmount * (discountPercentage / 100m),
            2,
            MidpointRounding.AwayFromZero);
        var subtotalAfterDiscount = subtotalAmount - discountAmount;

        if (pointsToSpend > subtotalAfterDiscount)
        {
            throw ServiceException.BadRequest(
                $"Los puntos a utilizar ({pointsToSpend}) no pueden superar el subtotal con descuento del pedido ({subtotalAfterDiscount}).");
        }

        var totalAmount = subtotalAfterDiscount - pointsToSpend;

        if (isCustomer)
        {
            var pendingOrder = new Order(
                0,
                branch,
                user,
                orderProducts,
                orderDishes,
                orderCombos,
                customer: customer,
                pointsEarned: 0m,
                pointsSpent: pointsToSpend,
                status: OrderStatuses.PendingPayment,
                discountPercentage: discountPercentage,
                discountAmount: discountAmount);

            var createdPending = await orders.CreatePendingAsync(pendingOrder);
            return createdPending.ToResponse();
        }

        var pointsPercentage = loyaltyOptions.Value.PointsPercentage;
        if (pointsPercentage < 0)
        {
            throw ServiceException.BadRequest(
                "El porcentaje de puntos configurado no puede ser negativo.");
        }

        var pointsEarned = customer is not null
            ? Order.CalculatePoints(totalAmount, pointsPercentage)
            : 0m;

        var (amountPaid, changeAmount) = ResolveCashPayment(request.AmountPaid, totalAmount);

        var order = new Order(
            0,
            branch,
            user,
            orderProducts,
            orderDishes,
            orderCombos,
            customer: customer,
            pointsEarned: pointsEarned,
            pointsSpent: pointsToSpend,
            status: OrderStatuses.InPreparation,
            amountPaid: amountPaid,
            changeAmount: changeAmount,
            discountPercentage: discountPercentage,
            discountAmount: discountAmount);

        var created = await orders.CreateWithStockDeductionAsync(order, updatedStorages, historyLines);
        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(created.Branch.Id);
        return created.ToResponse();
    }

    public async Task<OrderResponse> PayOrderAsync(
        int orderId,
        int cashierUserId,
        string userRole,
        int? userBranchId,
        PayOrderRequest request)
    {
        if (!string.Equals(userRole, Roles.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.BadRequest("Solo un cajero puede realizar el cobro de un pedido.");
        }

        if (!userBranchId.HasValue)
        {
            throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
        }

        var cashier = await users.GetByIdAsync(cashierUserId);
        if (cashier is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{cashierUserId}'.");
        }

        var order = await orders.GetByIdAsync(orderId);
        if (order is null || order.Branch.Id != userBranchId.Value)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
        }

        if (order.Status != OrderStatuses.PendingPayment)
        {
            throw ServiceException.Conflict("Este pedido ya fue pagado.");
        }

        var (amountPaid, _) = ResolveCashPayment(request.AmountPaid, order.TotalAmount);

        if (order.Customer is not null && order.PointsSpent > 0 && order.PointsSpent > order.Customer.Points)
        {
            throw ServiceException.BadRequest(
                $"Puntos insuficientes. El cliente tiene {order.Customer.Points} puntos disponibles y el pedido requiere {order.PointsSpent}.");
        }

        var fullDishes = await ResolveDishLinesAsync(
            order.Dishes.Select(d => new CreateOrderDishLineRequest(d.Dish.Id, d.Quantity)).ToList());
        var fullCombos = await ResolveComboLinesAsync(
            order.Combos.Select(c => new CreateOrderComboLineRequest(c.Combo.Id, c.Quantity)).ToList());

        var requiredByProductId = AggregateRequiredStock(order.Products, fullDishes, fullCombos);
        var (updatedStorages, historyLines) = await PrepareStockDeductionAsync(
            order.Branch,
            requiredByProductId,
            deduct: true);

        var pointsPercentage = loyaltyOptions.Value.PointsPercentage;
        if (pointsPercentage < 0)
        {
            throw ServiceException.BadRequest(
                "El porcentaje de puntos configurado no puede ser negativo.");
        }

        var pointsEarned = order.Customer is not null
            ? Order.CalculatePoints(order.TotalAmount, pointsPercentage)
            : 0m;

        order.MarkAsPaid(amountPaid, pointsEarned);

        var paid = await orders.PayWithStockDeductionAsync(order, cashier, updatedStorages, historyLines);
        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(paid.Branch.Id);
        return paid.ToResponse();
    }

    public async Task<PagedOrdersResponse> GetOrdersAsync(
        int? branchId,
        int userId,
        string userRole,
        int? userBranchId,
        string? status,
        int page,
        int pageSize,
        string? orderBy,
        bool? isDelayed = null)
    {
        if (branchId.HasValue)
        {
            var branch = await branches.GetByIdAsync(branchId.Value);
            if (branch is null)
            {
                throw ServiceException.NotFound($"No se encontró la sucursal con ID '{branchId.Value}'.");
            }
        }

        if (!string.IsNullOrWhiteSpace(status) && !OrderStatuses.IsValid(status))
        {
            throw ServiceException.BadRequest(
                $"El estatus '{status}' no es válido. Valores permitidos: {string.Join(", ", OrderStatuses.All)}.");
        }

        var (scopedBranchId, scopedUserId) = ResolveQueryScope(branchId, userId, userRole, userBranchId);

        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var uncompleteWindowMinutes = GetUncompleteWindowMinutes();

        DateTime? completedAtMax = null;
        if (string.Equals(userRole, Roles.BranchChief, StringComparison.OrdinalIgnoreCase) &&
            scopedBranchId.HasValue)
        {
            var lastReconciliationAt = await cashRegisterReconciliations.GetLatestReconciliationAtByBranchAsync(scopedBranchId.Value);
            if (!lastReconciliationAt.HasValue)
            {
                return new PagedOrdersResponse(0, page, pageSize, 0, []);
            }

            completedAtMax = lastReconciliationAt.Value.AddMinutes(-uncompleteWindowMinutes);
        }

        DateTime? includeCompletedSince = null;
        if (string.Equals(userRole, Roles.KitchenChief, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(status, OrderStatuses.InPreparation, StringComparison.OrdinalIgnoreCase))
        {
            includeCompletedSince = DateTime.UtcNow.AddMinutes(-uncompleteWindowMinutes);
        }

        var (totalCount, items) = await orders.SearchAsync(
            scopedBranchId,
            scopedUserId,
            status,
            page,
            pageSize,
            orderBy,
            completedAtMax,
            includeCompletedSince,
            isDelayed: isDelayed);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedOrdersResponse(
            totalCount,
            page,
            pageSize,
            totalPages,
            items.Select(o => o.ToResponse()).ToList());
    }

    public async Task<OrderResponse> GetOrderByIdAsync(
        int? branchId,
        int orderId,
        int userId,
        string userRole,
        int? userBranchId)
    {
        var order = branchId.HasValue
            ? await orders.GetByBranchAndIdAsync(branchId.Value, orderId)
            : await orders.GetByIdAsync(orderId);

        if (order is null)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
        }

        EnsureOrderReadAccess(order, userId, userRole, userBranchId);

        if (string.Equals(userRole, Roles.KitchenChief, StringComparison.OrdinalIgnoreCase) &&
            order.Status == OrderStatuses.PendingPayment)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
        }

        if (string.Equals(userRole, Roles.BranchChief, StringComparison.OrdinalIgnoreCase))
        {
            var lastReconciliationAt = await cashRegisterReconciliations
                .GetLatestReconciliationAtByBranchAsync(order.Branch.Id);

            if (!lastReconciliationAt.HasValue)
            {
                throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
            }

            var reconciliationCutoff = lastReconciliationAt.Value.AddMinutes(-GetUncompleteWindowMinutes());
            if (order.Status != OrderStatuses.Ready ||
                !order.CompletedAt.HasValue ||
                order.CompletedAt.Value > reconciliationCutoff)
            {
                throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
            }
        }

        return order.ToResponse();
    }

    public async Task<OrderResponse> MarkOrderCompletedAsync(
        int orderId,
        string userRole,
        int? userBranchId)
    {
        var order = await LoadKitchenChiefOrderAsync(orderId, userRole, userBranchId);

        if (order.Status == OrderStatuses.Ready)
        {
            throw ServiceException.Conflict("El pedido ya se encuentra en estado 'preparado'.");
        }

        order.MarkAsCompleted();
        await orders.UpdateAsync(order);

        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(order.Branch.Id);
        return order.ToResponse();
    }

    public async Task<OrderResponse> MarkOrderUncompletedAsync(
        int orderId,
        string userRole,
        int? userBranchId)
    {
        var order = await LoadKitchenChiefOrderAsync(orderId, userRole, userBranchId);

        if (order.Status != OrderStatuses.Ready)
        {
            throw ServiceException.Conflict("El pedido ya se encuentra en estado 'en preparación'.");
        }

        var uncompleteWindowMinutes = GetUncompleteWindowMinutes();
        var now = DateTime.UtcNow;
        if (!order.CompletedAt.HasValue ||
            now - order.CompletedAt.Value > TimeSpan.FromMinutes(uncompleteWindowMinutes))
        {
            throw ServiceException.Conflict(
                $"Solo se puede revertir un pedido durante los {uncompleteWindowMinutes} minutos posteriores a marcarlo como preparado.");
        }

        order.MarkAsUncompleted(now, uncompleteWindowMinutes);
        await orders.UpdateAsync(order);

        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(order.Branch.Id);
        return order.ToResponse();
    }

    public async Task<OrderResponse> MarkOrderDelayedAsync(
        int orderId,
        string userRole,
        int? userBranchId)
    {
        var order = await LoadKitchenChiefOrderAsync(orderId, userRole, userBranchId);

        if (order.Status != OrderStatuses.InPreparation)
        {
            throw ServiceException.Conflict("Solo los pedidos en preparación pueden marcarse como atrasados.");
        }

        if (order.IsDelayed)
        {
            throw ServiceException.Conflict("El pedido ya se encuentra marcado como atrasado.");
        }

        order.MarkAsDelayed();
        await orders.UpdateAsync(order);

        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(order.Branch.Id);
        return order.ToResponse();
    }

    public async Task CancelOrderAsync(
        int orderId,
        string userRole,
        int? userBranchId)
    {
        var order = await LoadKitchenChiefOrderAsync(orderId, userRole, userBranchId);

        if (order.Status != OrderStatuses.InPreparation)
        {
            throw ServiceException.Conflict("Solo los pedidos en preparación pueden cancelarse.");
        }

        var removed = await orders.RemoveAsync(order.Id);
        if (!removed)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
        }

        await kitchenOrderNotifier.NotifyOrdersUpdatedAsync(order.Branch.Id);
    }

    private async Task<Order> LoadKitchenChiefOrderAsync(int orderId, string userRole, int? userBranchId)
    {
        if (!string.Equals(userRole, Roles.KitchenChief, StringComparison.OrdinalIgnoreCase))
        {
            throw ServiceException.BadRequest("Solo el jefe de cocina puede cambiar el estatus de un pedido.");
        }

        if (!userBranchId.HasValue)
        {
            throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
        }

        var order = await orders.GetByIdAsync(orderId);
        if (order is null ||
            order.Branch.Id != userBranchId.Value ||
            order.Status == OrderStatuses.PendingPayment)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{orderId}'.");
        }

        return order;
    }

    private int GetUncompleteWindowMinutes()
    {
        var minutes = orderOptions.Value.UncompleteWindowMinutes;
        if (minutes < 0)
        {
            throw ServiceException.BadRequest(
                "El tiempo de gracia configurado para revertir pedidos no puede ser negativo.");
        }

        return minutes;
    }

    private static (decimal AmountPaid, decimal ChangeAmount) ResolveCashPayment(
        decimal? requestedAmountPaid,
        decimal totalAmount)
    {
        decimal amountPaid;
        if (!requestedAmountPaid.HasValue)
        {
            if (totalAmount == 0m)
            {
                amountPaid = 0m;
            }
            else
            {
                throw ServiceException.BadRequest(
                    "El monto pagado en efectivo (amountPaid) es obligatorio.");
            }
        }
        else
        {
            amountPaid = Math.Round(requestedAmountPaid.Value, 2, MidpointRounding.AwayFromZero);
        }

        if (amountPaid < totalAmount)
        {
            throw ServiceException.BadRequest(
                $"El monto pagado ({amountPaid}) no puede ser menor al total del pedido ({totalAmount}).");
        }

        var changeAmount = Math.Round(amountPaid - totalAmount, 2, MidpointRounding.AwayFromZero);
        return (amountPaid, changeAmount);
    }

    private async Task<(List<BranchStorage> UpdatedStorages, List<BranchStorageHistoryProduct> HistoryLines)> PrepareStockDeductionAsync(
        Branch branch,
        Dictionary<int, (Product Product, decimal RequiredQuantity)> requiredByProductId,
        bool deduct)
    {
        var updatedStorages = new List<BranchStorage>();
        var historyLines = new List<BranchStorageHistoryProduct>();

        if (requiredByProductId.Count == 0)
        {
            return (updatedStorages, historyLines);
        }

        var storages = await branchStorages.GetByBranchAndProductsAsync(
            branch.Id,
            requiredByProductId.Keys.ToList());
        var storageByProductId = storages.ToDictionary(s => s.Product.Id);

        foreach (var (productId, (product, requiredQty)) in requiredByProductId)
        {
            if (!storageByProductId.TryGetValue(productId, out var storage))
            {
                throw ServiceException.BadRequest(
                    $"No hay existencias de '{product.Description}' en el almacén de la sucursal '{branch.Name}'.");
            }

            if (storage.CurrentStock < requiredQty)
            {
                throw ServiceException.BadRequest(
                    $"Stock insuficiente para '{product.Description}' en la sucursal '{branch.Name}'. Disponible: {storage.CurrentStock}, requerido: {requiredQty}.");
            }

            if (deduct)
            {
                storage.RemoveStock(requiredQty);
                updatedStorages.Add(storage);
                historyLines.Add(new BranchStorageHistoryProduct(
                    storage.Product,
                    requiredQty,
                    storage.Product.CostPrice ?? 0m));
            }
        }

        return (updatedStorages, historyLines);
    }

    private async Task<List<OrderProduct>> ResolveProductLinesAsync(
        IReadOnlyList<CreateOrderProductLineRequest>? lines)
    {
        if (lines is null || lines.Count == 0)
        {
            return [];
        }

        var result = new List<OrderProduct>();
        foreach (var line in lines)
        {
            var product = await products.GetByIdAsync(line.ProductId);
            if (product is null)
            {
                throw ServiceException.NotFound($"No se encontró el producto con ID '{line.ProductId}'.");
            }

            if (product.IsSupply)
            {
                throw ServiceException.BadRequest(
                    $"El producto '{product.Description}' (ID '{product.Id}') es un insumo y no puede venderse directamente en un pedido.");
            }

            result.Add(new OrderProduct(product, line.Quantity, product.SalePrice ?? 0m));
        }

        return result;
    }

    private async Task<List<OrderDish>> ResolveDishLinesAsync(
        IReadOnlyList<CreateOrderDishLineRequest>? lines)
    {
        if (lines is null || lines.Count == 0)
        {
            return [];
        }

        var result = new List<OrderDish>();
        foreach (var line in lines)
        {
            var dish = await dishes.GetByIdAsync(line.DishId);
            if (dish is null)
            {
                throw ServiceException.NotFound($"No se encontró el platillo con ID '{line.DishId}'.");
            }

            result.Add(new OrderDish(dish, line.Quantity, dish.Price));
        }

        return result;
    }

    private async Task<List<OrderCombo>> ResolveComboLinesAsync(
        IReadOnlyList<CreateOrderComboLineRequest>? lines)
    {
        if (lines is null || lines.Count == 0)
        {
            return [];
        }

        var result = new List<OrderCombo>();
        foreach (var line in lines)
        {
            var combo = await combos.GetByIdAsync(line.ComboId);
            if (combo is null)
            {
                throw ServiceException.NotFound($"No se encontró el combo con ID '{line.ComboId}'.");
            }

            result.Add(new OrderCombo(combo, line.Quantity, combo.Price));
        }

        return result;
    }

    private static Dictionary<int, (Product Product, decimal RequiredQuantity)> AggregateRequiredStock(
        IEnumerable<OrderProduct> orderProducts,
        IEnumerable<OrderDish> orderDishes,
        IEnumerable<OrderCombo> orderCombos)
    {
        var required = new Dictionary<int, (Product Product, decimal RequiredQuantity)>();

        void AddRequirement(Product product, decimal qty)
        {
            if (required.TryGetValue(product.Id, out var existing))
            {
                required[product.Id] = (existing.Product, existing.RequiredQuantity + qty);
            }
            else
            {
                required[product.Id] = (product, qty);
            }
        }

        foreach (var line in orderProducts)
        {
            AddRequirement(line.Product, line.Quantity);
        }

        foreach (var line in orderDishes)
        {
            foreach (var ingredient in line.Dish.Recipe)
            {
                AddRequirement(ingredient.Product, ingredient.Quantity * line.Quantity);
            }
        }

        foreach (var line in orderCombos)
        {
            foreach (var comboProduct in line.Combo.Products)
            {
                AddRequirement(comboProduct.Product, comboProduct.Quantity * line.Quantity);
            }

            foreach (var comboDish in line.Combo.Dishes)
            {
                foreach (var ingredient in comboDish.Dish.Recipe)
                {
                    AddRequirement(ingredient.Product, ingredient.Quantity * comboDish.Quantity * line.Quantity);
                }
            }
        }

        return required;
    }

    private static (int? BranchId, int? CreatedByUserId) ResolveQueryScope(
        int? requestedBranchId,
        int userId,
        string userRole,
        int? userBranchId)
    {
        if (string.Equals(userRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(userRole, Roles.OpChief, StringComparison.OrdinalIgnoreCase))
        {
            return (requestedBranchId, null);
        }

        if (string.Equals(userRole, Roles.Customer, StringComparison.OrdinalIgnoreCase))
        {
            return (requestedBranchId, userId);
        }

        if (!userBranchId.HasValue)
        {
            throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
        }

        if (requestedBranchId.HasValue && requestedBranchId.Value != userBranchId.Value)
        {
            throw ServiceException.BadRequest("Solo puedes consultar pedidos de tu propia sucursal.");
        }

        return (userBranchId.Value, null);
    }

    private static void EnsureOrderReadAccess(
        Order order,
        int userId,
        string userRole,
        int? userBranchId)
    {
        if (string.Equals(userRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(userRole, Roles.OpChief, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(userRole, Roles.Customer, StringComparison.OrdinalIgnoreCase))
        {
            if (order.CreatedByUser.ID != userId && order.Customer?.ID != userId)
            {
                throw ServiceException.NotFound($"No se encontró el pedido con ID '{order.Id}'.");
            }

            return;
        }

        if (!userBranchId.HasValue || order.Branch.Id != userBranchId.Value)
        {
            throw ServiceException.NotFound($"No se encontró el pedido con ID '{order.Id}'.");
        }
    }

    private async Task<User?> ResolveOrderCustomerAsync(User currentUser, string userRole, int? requestedCustomerId)
    {
        if (string.Equals(userRole, Roles.Customer, StringComparison.OrdinalIgnoreCase))
        {
            if (requestedCustomerId.HasValue && requestedCustomerId.Value != currentUser.ID)
            {
                throw ServiceException.BadRequest("Un cliente no puede asignar un pedido a otro cliente.");
            }

            return currentUser;
        }

        if (string.Equals(userRole, Roles.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            if (!requestedCustomerId.HasValue)
            {
                return null;
            }

            var customer = await users.GetByIdAsync(requestedCustomerId.Value);
            if (customer is null)
            {
                throw ServiceException.NotFound($"No se encontró el cliente con ID '{requestedCustomerId.Value}'.");
            }

            if (!string.Equals(customer.Role, Roles.Customer, StringComparison.OrdinalIgnoreCase))
            {
                throw ServiceException.BadRequest(
                    $"El usuario con ID '{requestedCustomerId.Value}' no tiene rol de cliente.");
            }

            return customer;
        }

        return null;
    }
}
