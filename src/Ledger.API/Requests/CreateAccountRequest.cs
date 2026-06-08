namespace Ledger.API.Requests;

/// <summary>
/// HTTP request body for POST /api/accounts.
/// Kept separate from the MediatR command — the API contract can evolve
/// independently of the application layer.
/// </summary>
public sealed record CreateAccountRequest(
    string OwnerId,
    string OwnerName,
    string Currency);
