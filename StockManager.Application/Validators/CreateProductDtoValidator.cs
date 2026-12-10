using FluentValidation;
using StockManager.Application.DTOs.Products;
using StockManager.Domain.Enums;

namespace StockManager.Application.Validators;

public class CreateProductDtoValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(150).WithMessage("Nome pode ter no máximo 150 caracteres.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Descrição pode ter no máximo 500 caracteres.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Preço deve ser maior que zero.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU é obrigatório.")
            .MaximumLength(50).WithMessage("SKU pode ter no máximo 50 caracteres.");

        RuleFor(x => x.Barcode)
            .MaximumLength(50).WithMessage("Código de barras pode ter no máximo 50 caracteres.");

        RuleFor(x => x.MinimumStock)
            .GreaterThanOrEqualTo(0).WithMessage("Estoque mínimo não pode ser negativo.");

        RuleFor(x => x.UnitMeasure)
            .Must(v => Enum.IsDefined(typeof(UnitMeasure), v)).WithMessage("Unidade de medida inválida.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Categoria é obrigatória.");
    }
}

public class UpdateProductDtoValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductDtoValidator()
    {
        Include(new CreateProductDtoValidator());
    }
}
