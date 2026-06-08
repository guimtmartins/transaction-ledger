using Ledger.Application.Common.Exceptions;
using Ledger.Application.Common.Interfaces;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Commands.Deposit;

public sealed class DepositCommandHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<DepositCommand, Unit>
{
    public async Task<Unit> Handle(DepositCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(Account), command.AccountId);

        account.Deposit(command.Amount, command.Description, command.InitiatedByUserId);

        await accountRepository.UpdateAsync(account, cancellationToken);

        await eventStore.AppendEventsAsync(
            streamId: account.Id,
            events: account.DomainEvents,
            initiatedByUserId: command.InitiatedByUserId,
            correlationId: Guid.NewGuid().ToString(),
            cancellationToken: cancellationToken);

        account.ClearDomainEvents();

        return Unit.Value;
    }
}
