namespace Ledger.API.Requests;

public sealed record WithdrawRequest(
    decimal Amount,
    string Description,
    string InitiatedByUserId);
