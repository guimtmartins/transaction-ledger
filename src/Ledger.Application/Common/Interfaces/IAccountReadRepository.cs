using Ledger.Application.DTOs;

namespace Ledger.Application.Common.Interfaces;

/// <summary>
/// Read-only repository for account queries.
/// Separate from IAccountRepository (which is the write-side aggregate repository)
/// to enforce CQRS — queries never load a full aggregate, only projections.
/// </summary>
public interface IAccountReadRepository
{
    Task<(IReadOnlyList<AccountDto> Items, int TotalCount)> ListAsync(
        string? ownerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
