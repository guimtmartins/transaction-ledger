namespace Ledger.Application.DTOs;

/// <summary>Read projection of an Account returned by queries.</summary>
public sealed record AccountDto(
    Guid Id,
    string OwnerId,
    string OwnerName,
    decimal Balance,
    string Currency,
    string Status,
    DateTimeOffset CreatedAt);
