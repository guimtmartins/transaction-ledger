using MediatR;

namespace Ledger.Application.Accounts.Commands.Deposit;

public sealed record DepositCommand(
    Guid AccountId,
    decimal Amount,
    string Description,
    string InitiatedByUserId) : IRequest<Unit>;
