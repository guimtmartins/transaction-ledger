using FluentValidation;

namespace Ledger.Application.Accounts.Commands.Withdraw;

public sealed class WithdrawCommandValidator : AbstractValidator<WithdrawCommand>
{
    public WithdrawCommandValidator()
    {
        RuleFor(x => x.AccountId)
            .NotEmpty().WithMessage("AccountId is required.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Withdrawal amount must be greater than zero.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(512);

        RuleFor(x => x.InitiatedByUserId)
            .NotEmpty().WithMessage("InitiatedByUserId is required.")
            .MaximumLength(256);
    }
}
