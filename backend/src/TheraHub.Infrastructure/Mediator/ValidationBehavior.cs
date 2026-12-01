using FluentValidation;
using FluentValidation.Results;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Abstractions.Results;

namespace TheraHub.Infrastructure.Mediator;

public class ValidationBehavior<TRequest, TResult> : IPipelineBehavior<TRequest, TResult>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<Result<TResult>> HandleAsync(
        TRequest request,
        Func<Task<Result<TResult>>> next,
        CancellationToken cancellationToken = default)
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = new List<ValidationFailure>();

        // Sequential on purpose: async rules may share the same scoped DbContext, which is not thread-safe.
        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors.Where(error => error is not null));
        }

        if (failures.Count == 0)
            return await next();

        var fields = failures
            .GroupBy(failure => FieldPath.ToCamelCase(failure.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

        return Error.Validation(fields);
    }
}
