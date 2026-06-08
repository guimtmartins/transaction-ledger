using FluentValidation;

namespace Ledger.Application.Accounts.Commands.Transfer;

public sealed class TransferCommandValidator : AbstractValidator<TransferCommand>
{
    public TransferCommandValidator()
    {
        RuleFor(x => x.SourceAccountId)
            .NotEmpty().WithMessage("SourceAccountId is required.");

        RuleFor(x => x.DestinationAccountId)
            .NotEmpty().WithMessage("DestinationAccountId is required.")
            .NotEqual(x => x.SourceAccountId).WithMessage("Source and destination accounts must be different.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Transfer amount must be greater than zero.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(512);

        RuleFor(x => x.InitiatedByUserId)
            .NotEmpty().WithMessage("InitiatedByUserId is required.")
            .MaximumLength(256);
    }
}
