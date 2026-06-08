using MediatR;

namespace Ledger.Application.Accounts.Commands.Transfer;

public sealed record TransferCommand(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Description,
    string InitiatedByUserId) : IRequest<Guid>;
