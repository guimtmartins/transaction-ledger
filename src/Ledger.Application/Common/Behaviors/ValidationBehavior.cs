using FluentValidation;
using MediatR;
using ValidationException = Ledger.Application.Common.Exceptions.ValidationException;

namespace Ledger.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs all registered FluentValidation validators
/// before a command handler executes.
///
/// Benefits:
/// - Validation is centralized — handlers receive only valid data.
/// - Handlers stay focused on business logic, not input sanitization.
/// - Works automatically for any IRequest that has a registered IValidator.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count > 0)
            throw new ValidationException(failures.Select(f => f.ErrorMessage));

        return await next();
    }
}
