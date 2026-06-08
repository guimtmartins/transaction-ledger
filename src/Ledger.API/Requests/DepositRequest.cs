namespace Ledger.API.Requests;

public sealed record DepositRequest(
    decimal Amount,
    string Description,
    string InitiatedByUserId);
