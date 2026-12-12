using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Payment.Application.Behaviour
{
    public class UnhandledExceptionBehaviour<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly ILogger<
            UnhandledExceptionBehaviour<TRequest, TResponse>>
            _logger;

        public UnhandledExceptionBehaviour(ILogger<UnhandledExceptionBehaviour<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            try
            {
                // Execute the remaining pipeline behaviours
                // and the actual request handler.
                return await next();
            }
            catch (ValidationException)
            {
                // Validation failures are expected application
                // errors, not unexpected system failures.
                throw;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Cancellation is part of normal shutdown
                // or request cancellation.
                throw;
            }
            catch (Exception ex)
            {
                var requestName = typeof(TRequest).Name;

                // Log unexpected exceptions centrally.
                // Avoid logging complete payment request payloads.
                _logger.LogError(
                    ex,
                    "Unhandled exception in Payment Service. " +
                    "Request: {RequestName}",
                    requestName);

                // Preserve the original exception so that the
                // API or message broker can handle it correctly.
                throw;
            }
        }
    }
}