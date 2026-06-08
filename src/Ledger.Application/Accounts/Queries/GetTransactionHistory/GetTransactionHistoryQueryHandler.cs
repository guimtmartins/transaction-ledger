using Ledger.Application.Common.Exceptions;
using Ledger.Application.Common.Interfaces;
using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetTransactionHistory;

public sealed class GetTransactionHistoryQueryHandler(
    IAccountRepository accountRepository,
    IEventStoreRepository eventStore)
    : IRequestHandler<GetTransactionHistoryQuery, PagedResult<TransactionDto>>
{
    public async Task<PagedResult<TransactionDto>> Handle(
        GetTransactionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var exists = await accountRepository.GetByIdAsync(query.AccountId, cancellationToken);
        if (exists is null)
            throw new NotFoundException(nameof(Account), query.AccountId);

        var (events, totalCount) = await eventStore.GetEventsPagedAsync(
            streamId: query.AccountId,
            page: query.Page,
            pageSize: query.PageSize,
            cancellationToken: cancellationToken);

        var items = events
            .Select(e => new TransactionDto(
                Id: e.Id,
                StreamId: e.StreamId,
                EventType: e.EventType.Split(',')[0].Split('.').Last(),
                EventData: e.EventData,
                Version: e.Version,
                OccurredAt: e.OccurredAt,
                InitiatedByUserId: e.InitiatedByUserId,
                CorrelationId: e.CorrelationId))
            .ToList()
            .AsReadOnly();

        return new PagedResult<TransactionDto>(
            Items: items,
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount);
    }
}
