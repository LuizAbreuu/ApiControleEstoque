using FluentValidation;
using StockManager.Application.DTOs.Users;

namespace StockManager.Application.Validators;

internal static class UserRules
{
    public static readonly string[] Roles = { "Admin", "Employee" };

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.")
            .Matches("[A-Z]").WithMessage("A senha deve conter ao menos uma letra maiúscula.")
            .Matches("[a-z]").WithMessage("A senha deve conter ao menos uma letra minúscula.")
            .Matches("[0-9]").WithMessage("A senha deve conter ao menos um número.");
}

public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome pode ter no máximo 100 caracteres.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("E-mail é obrigatório.")
            .EmailAddress().WithMessage("E-mail inválido.")
            .MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().WithMessage("Senha é obrigatória.").ValidPassword();
        RuleFor(x => x.Role).Must(r => UserRules.Roles.Contains(r, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Perfil inválido. Use 'Admin' ou 'Employee'.");
    }
}

public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
{
    public UpdateUserDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome pode ter no máximo 100 caracteres.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("E-mail é obrigatório.")
            .EmailAddress().WithMessage("E-mail inválido.")
            .MaximumLength(150);
        RuleFor(x => x.Password!).ValidPassword().When(x => !string.IsNullOrEmpty(x.Password));
        RuleFor(x => x.Role).Must(r => UserRules.Roles.Contains(r, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Perfil inválido. Use 'Admin' ou 'Employee'.");
    }
}
