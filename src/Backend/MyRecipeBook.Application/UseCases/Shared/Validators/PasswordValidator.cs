using FluentValidation;
using MyRecipeBook.Exception;

namespace MyRecipeBook.Application.UseCases.Shared.Validators;

public static class PasswordValidator
{
    internal static IRuleBuilderOptions<TRequest, string> Password<TRequest>(this IRuleBuilderInitial<TRequest, string> rulebuilder) 
    {
        return rulebuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ResourceMessageException.VALIDATION_PASSWORD_REQUIRED)
            .MinimumLength(6)
            .WithMessage(ResourceMessageException.VALIDATION_PASSWORD_REQUIRED);
    }
}
