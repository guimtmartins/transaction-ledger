using FluentValidation;

namespace Ledger.Application.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    private static readonly HashSet<string> SupportedCurrencies = ["AUD", "USD", "EUR", "GBP", "BRL"];

    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.OwnerId)
            .NotEmpty().WithMessage("OwnerId is required.")
            .MaximumLength(256);

        RuleFor(x => x.OwnerName)
            .NotEmpty().WithMessage("OwnerName is required.")
            .MaximumLength(512);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3).WithMessage("Currency must be a 3-letter ISO 4217 code.")
            .Must(c => SupportedCurrencies.Contains(c.ToUpperInvariant()))
            .WithMessage($"Currency must be one of: {string.Join(", ", SupportedCurrencies)}.");
    }
}
