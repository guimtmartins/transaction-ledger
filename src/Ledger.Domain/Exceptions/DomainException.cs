namespace Ledger.Domain.Exceptions;

/// <summary>
/// Thrown when a domain invariant is violated.
/// These exceptions represent business rule failures, not infrastructure errors.
/// They should be caught at the API boundary and returned as 422 Unprocessable Entity.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
