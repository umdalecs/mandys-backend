using FluentValidation;
using Mandys.Application.DTOs;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;

namespace Mandys.Api.Validators;

public class UpdateBranchStorageRequestValidator : AbstractValidator<UpdateBranchStorageRequest>
{
    public UpdateBranchStorageRequestValidator()
    {
        RuleFor(x => x.MinimumStock)
            .GreaterThan(0)
            .WithMessage("El stock mínimo tiene que ser mayor a 0.")
            .LessThanOrEqualTo(10_000)
            .WithMessage("El stock mínimo no puede ser mayor a 10,000.");
    }
}

public class StorageInProductLineValidator : AbstractValidator<CreateStorageInProductLineRequest>
{
    public StorageInProductLineValidator(IProductRepository products)
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("Los IDs de productos en el movimiento deben ser mayores a 0.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Las cantidades en el movimiento deben ser mayores a 0.");

        RuleFor(x => x.CostPrice)
            .GreaterThan(0)
            .WithMessage("El costo de compra tiene que ser mayor a 0.")
            .LessThanOrEqualTo(10_000)
            .WithMessage("El costo de compra no puede ser mayor a 10,000.")
            .When(x => x.CostPrice.HasValue);

        RuleFor(x => x)
            .MustAsync(async (line, _) =>
            {
                if (line.ProductId <= 0 || decimal.IsInteger(line.Quantity))
                {
                    return true;
                }

                var product = await products.GetByIdAsync(line.ProductId);
                return product is null || MeasureUnits.IsValidQuantity(product.MeasureUnit, line.Quantity);
            })
            .WithMessage($"Las cantidades para productos con unidad de medida '{MeasureUnits.Units}' deben ser números enteros.");
    }
}

public class StorageOutProductLineValidator : AbstractValidator<CreateStorageOutProductLineRequest>
{
    public StorageOutProductLineValidator(IProductRepository products)
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("Los IDs de productos en el movimiento deben ser mayores a 0.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Las cantidades en el movimiento deben ser mayores a 0.");

        RuleFor(x => x)
            .MustAsync(async (line, _) =>
            {
                if (line.ProductId <= 0 || decimal.IsInteger(line.Quantity))
                {
                    return true;
                }

                var product = await products.GetByIdAsync(line.ProductId);
                return product is null || MeasureUnits.IsValidQuantity(product.MeasureUnit, line.Quantity);
            })
            .WithMessage($"Las cantidades para productos con unidad de medida '{MeasureUnits.Units}' deben ser números enteros.");
    }
}

public class CreateStorageInRequestValidator : AbstractValidator<CreateStorageInRequest>
{
    public CreateStorageInRequestValidator(IProductRepository products)
    {
        RuleFor(x => x.Folio)
            .NotNull()
            .NotEmpty()
            .MaximumLength(50)
            .WithMessage("El folio es obligatorio y no puede superar los 50 caracteres.");

        RuleFor(x => x.SupplierName)
            .NotNull()
            .NotEmpty()
            .MaximumLength(150)
            .WithMessage("El nombre del proveedor es obligatorio y no puede superar los 150 caracteres.");

        RuleFor(x => x.Products)
            .NotNull()
            .NotEmpty()
            .WithMessage("El movimiento debe incluir al menos un producto.");

        RuleForEach(x => x.Products).SetValidator(new StorageInProductLineValidator(products));

        RuleFor(x => x.Products)
            .Must(lines => lines!.GroupBy(l => l.ProductId).All(g => g.Count() == 1))
            .When(x => x.Products is not null)
            .WithMessage("Los productos del movimiento no pueden estar duplicados.");
    }
}

public class CreateStorageOutRequestValidator : AbstractValidator<CreateStorageOutRequest>
{
    public CreateStorageOutRequestValidator(IProductRepository products)
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(255)
            .WithMessage("El motivo de salida es obligatorio y no puede superar los 255 caracteres.");

        RuleFor(x => x.Products)
            .NotEmpty()
            .WithMessage("El movimiento debe incluir al menos un producto.");

        RuleForEach(x => x.Products).SetValidator(new StorageOutProductLineValidator(products));

        RuleFor(x => x.Products)
            .Must(lines => lines!.GroupBy(l => l.ProductId).All(g => g.Count() == 1))
            .When(x => x.Products is not null)
            .WithMessage("Los productos del movimiento no pueden estar duplicados.");
    }
}
