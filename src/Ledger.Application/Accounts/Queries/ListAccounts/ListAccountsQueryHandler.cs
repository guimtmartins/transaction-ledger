using Ledger.Application.Common.Interfaces;
using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Queries.ListAccounts;

public sealed class ListAccountsQueryHandler(IAccountReadRepository readRepository)
    : IRequestHandler<ListAccountsQuery, PagedResult<AccountDto>>
{
    public async Task<PagedResult<AccountDto>> Handle(
        ListAccountsQuery query,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await readRepository.ListAsync(
            ownerId: query.OwnerId,
            page: query.Page,
            pageSize: query.PageSize,
            cancellationToken: cancellationToken);

        return new PagedResult<AccountDto>(
            Items: items,
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount);
    }
}
