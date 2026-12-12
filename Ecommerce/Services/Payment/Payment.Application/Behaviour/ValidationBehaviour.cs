using FluentValidation;
using MediatR;

namespace Payment.Application.Behaviour
{
    public class ValidationBehaviour<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>>
            _validators;

        public ValidationBehaviour(
            IEnumerable<IValidator<TRequest>> validators)
        {
            _validators = validators;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            // Skip validation when the request does not
            // have any registered validators.
            if (!_validators.Any())
            {
                return await next();
            }

            var context =
                new ValidationContext<TRequest>(request);

            // Execute validators sequentially to avoid potential
            // concurrency issues with shared scoped dependencies.
            var failures =
                new List<FluentValidation.Results.ValidationFailure>();

            foreach (var validator in _validators)
            {
                var result = await validator.ValidateAsync(
                    context,
                    cancellationToken);

                failures.AddRange(result.Errors);
            }

            // Stop the request before reaching the handler
            // when any validation rule fails.
            if (failures.Count > 0)
            {
                throw new ValidationException(failures);
            }

            // Continue to the next pipeline behaviour
            // or the actual request handler.
            return await next();
        }
    }
}