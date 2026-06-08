using Ledger.Application.Common.Interfaces;
using Ledger.Application.DTOs;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Commands.CreateAccount;

/// <summary>
/// Opens a new account and persists both the read model and the event store entry.
///
/// Write flow (CQRS command side):
/// 1. Create the aggregate via domain factory method.
/// 2. Persist the read model (for query performance).
/// 3. Append domain events to the event store (the immutable audit trail).
/// 4. Return a lightweight DTO — never return the domain aggregate directly.
/// </summary>
public sealed class CreateAccountCommandHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<CreateAccountCommand, AccountDto>
{
    public async Task<AccountDto> Handle(
        CreateAccountCommand command,
        CancellationToken cancellationToken)
    {
        var account = Account.Open(command.OwnerId, command.OwnerName, command.Currency);

        await accountRepository.AddAsync(account, cancellationToken);

        await eventStore.AppendEventsAsync(
            streamId: account.Id,
            events: account.DomainEvents,
            initiatedByUserId: command.OwnerId,
            correlationId: Guid.NewGuid().ToString(),
            cancellationToken: cancellationToken);

        account.ClearDomainEvents();

        return ToDto(account);
    }

    private static AccountDto ToDto(Account account) => new(
        Id: account.Id,
        OwnerId: account.OwnerId,
        OwnerName: account.OwnerName,
        Balance: account.Balance.Amount,
        Currency: account.Balance.Currency,
        Status: account.Status.ToString(),
        CreatedAt: account.CreatedAt);
}
