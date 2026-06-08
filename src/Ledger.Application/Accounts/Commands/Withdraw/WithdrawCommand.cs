using MediatR;

namespace Ledger.Application.Accounts.Commands.Withdraw;

public sealed record WithdrawCommand(
    Guid AccountId,
    decimal Amount,
    string Description,
    string InitiatedByUserId) : IRequest<Unit>;
