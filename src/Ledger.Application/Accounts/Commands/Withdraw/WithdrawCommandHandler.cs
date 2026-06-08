using Ledger.Application.Common.Exceptions;
using Ledger.Application.Common.Interfaces;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Commands.Withdraw;

public sealed class WithdrawCommandHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<WithdrawCommand, Unit>
{
    public async Task<Unit> Handle(WithdrawCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(Account), command.AccountId);

        account.Withdraw(command.Amount, command.Description, command.InitiatedByUserId);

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
