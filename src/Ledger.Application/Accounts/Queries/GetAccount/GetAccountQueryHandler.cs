using Ledger.Application.Common.Exceptions;
using Ledger.Application.DTOs;
using Ledger.Domain.Accounts;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetAccount;

public sealed class GetAccountQueryHandler(IAccountRepository accountRepository)
    : IRequestHandler<GetAccountQuery, AccountDto>
{
    public async Task<AccountDto> Handle(GetAccountQuery query, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(query.AccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(Account), query.AccountId);

        return new AccountDto(
            Id: account.Id,
            OwnerId: account.OwnerId,
            OwnerName: account.OwnerName,
            Balance: account.Balance.Amount,
            Currency: account.Balance.Currency,
            Status: account.Status.ToString(),
            CreatedAt: account.CreatedAt);
    }
}
