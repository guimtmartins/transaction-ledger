namespace Ledger.Domain.Accounts;

/// <summary>
/// Repository contract defined in the Domain layer.
/// The Domain has no knowledge of how accounts are persisted —
/// it only declares what it needs. Infrastructure provides the implementation.
/// </summary>
public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task AddAsync(Account account, CancellationToken cancellationToken = default);
    Task UpdateAsync(Account account, CancellationToken cancellationToken = default);
}
