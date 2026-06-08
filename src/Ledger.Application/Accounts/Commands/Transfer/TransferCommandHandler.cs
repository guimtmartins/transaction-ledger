using Ledger.Application.Common.Exceptions;
using Ledger.Application.Common.Interfaces;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Commands.Transfer;

/// <summary>
/// Handles a funds transfer between two accounts.
///
/// Transfer flow:
/// 1. Load both accounts (fail fast if either is missing).
/// 2. Debit the source account via domain method (raises TransferInitiatedEvent).
/// 3. Credit the destination account via domain method (raises TransferReceivedEvent).
/// 4. Persist both account read models.
/// 5. Append events for both streams to the event store.
///
/// Note: In production this would use an outbox pattern or saga to ensure atomicity
/// across two aggregates. For this portfolio project a single DbContext transaction
/// provides sufficient consistency guarantees.
/// </summary>
public sealed class TransferCommandHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<TransferCommand, Guid>
{
    public async Task<Guid> Handle(TransferCommand command, CancellationToken cancellationToken)
    {
        var source = await accountRepository.GetByIdAsync(command.SourceAccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(Account), command.SourceAccountId);

        var destination = await accountRepository.GetByIdAsync(command.DestinationAccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(Account), command.DestinationAccountId);

        var correlationId = Guid.NewGuid().ToString();

        var transferId = source.InitiateTransfer(
            destinationAccountId: destination.Id,
            amount: command.Amount,
            description: command.Description,
            initiatedByUserId: command.InitiatedByUserId);

        destination.ReceiveTransfer(
            sourceAccountId: source.Id,
            transferId: transferId,
            amount: command.Amount,
            currency: source.Balance.Currency,
            description: command.Description,
            initiatedByUserId: command.InitiatedByUserId);

        await accountRepository.UpdateAsync(source, cancellationToken);
        await accountRepository.UpdateAsync(destination, cancellationToken);

        await eventStore.AppendEventsAsync(
            streamId: source.Id,
            events: source.DomainEvents,
            initiatedByUserId: command.InitiatedByUserId,
            correlationId: correlationId,
            cancellationToken: cancellationToken);

        await eventStore.AppendEventsAsync(
            streamId: destination.Id,
            events: destination.DomainEvents,
            initiatedByUserId: command.InitiatedByUserId,
            correlationId: correlationId,
            cancellationToken: cancellationToken);

        source.ClearDomainEvents();
        destination.ClearDomainEvents();

        return transferId;
    }
}
