using FluentValidation;
using StockManager.Application.DTOs;

namespace StockManager.Application.Validators;

public class PaginationQueryDtoValidator : AbstractValidator<PaginationQueryDto>
{
    public const int MaxPageSize = 100;

    public PaginationQueryDtoValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage("PageNumber deve ser maior ou igual a 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize)
            .WithMessage($"PageSize deve estar entre 1 e {MaxPageSize}.");
    }
}
