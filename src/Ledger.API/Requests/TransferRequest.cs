namespace Ledger.API.Requests;

public sealed record TransferRequest(
    Guid DestinationAccountId,
    decimal Amount,
    string Description,
    string InitiatedByUserId);
