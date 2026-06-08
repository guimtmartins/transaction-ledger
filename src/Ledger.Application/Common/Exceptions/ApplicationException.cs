namespace Ledger.Application.Common.Exceptions;

/// <summary>Thrown when a requested resource does not exist.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} with identifier '{key}' was not found.");

/// <summary>Thrown when a command violates a validation rule.</summary>
public sealed class ValidationException(IEnumerable<string> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyList<string> Errors { get; } = errors.ToList().AsReadOnly();
}
