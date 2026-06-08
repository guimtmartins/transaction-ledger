using Ledger.Application.Common.Exceptions;
using Ledger.Application.Common.Interfaces;
using Ledger.Application.DTOs;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetTransactionHistory;

public sealed class GetTransactionHistoryQueryHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<GetTransactionHistoryQuery, IReadOnlyList<TransactionDto>>
{
    public async Task<IReadOnlyList<TransactionDto>> Handle(
        GetTransactionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        // Verify account exists before querying the event store
        var exists = await accountRepository.GetByIdAsync(query.AccountId, cancellationToken);
        if (exists is null)
            throw new NotFoundException(nameof(Account), query.AccountId);

        var events = await eventStore.GetEventsAsync(query.AccountId, cancellationToken);

        return events
            .Select(e => new TransactionDto(
                Id: e.Id,
                StreamId: e.StreamId,
                EventType: e.EventType.Split(',')[0].Split('.').Last(), // friendly name
                EventData: e.EventData,
                Version: e.Version,
                OccurredAt: e.OccurredAt,
                InitiatedByUserId: e.InitiatedByUserId,
                CorrelationId: e.CorrelationId))
            .ToList()
            .AsReadOnly();
    }
}
