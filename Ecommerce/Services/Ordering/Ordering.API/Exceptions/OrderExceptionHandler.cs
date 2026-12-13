using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Exceptions;
using Ordering.Core.Exceptions;

namespace Ordering.API.Exceptions
{
    public class OrderExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<OrderExceptionHandler>
            _logger;

        public OrderExceptionHandler(
            ILogger<OrderExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // Map known business exceptions to HTTP responses.
            var statusCode = exception switch
            {
                OrderNotFoundException =>
                    StatusCodes.Status404NotFound,

                OrderWorkflowException =>
                    StatusCodes.Status409Conflict,

                ValidationException =>
                    StatusCodes.Status400BadRequest,

                _ => StatusCodes.Status500InternalServerError
            };

            var title = statusCode switch
            {
                StatusCodes.Status404NotFound =>
                    "Order not found",

                StatusCodes.Status409Conflict =>
                    "Order workflow conflict",

                StatusCodes.Status400BadRequest =>
                    "Validation failed",

                _ => "Internal server error"
            };

            // Unexpected server errors should be logged
            // without exposing internal details to clients.
            if (statusCode ==
                StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(
                    exception,
                    "Unexpected Ordering Service error.");
            }
            else
            {
                _logger.LogWarning(
                    "Ordering request rejected: {Message}",
                    exception.Message);
            }

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,

                Detail = statusCode ==
                    StatusCodes.Status500InternalServerError
                        ? "An unexpected error occurred."
                        : exception.Message,

                Instance = httpContext.Request.Path.Value
            };

            // Include field-level validation errors.
            if (exception is ValidationException
                validationException)
            {
                problemDetails.Detail =
                    "One or more validation errors occurred.";

                problemDetails.Extensions["errors"] =
                    validationException.Errors
                        .GroupBy(x => x.PropertyName)
                        .ToDictionary(
                            group => group.Key,
                            group => group
                                .Select(x => x.ErrorMessage)
                                .ToArray());
            }

            // Include the request trace identifier to help
            // correlate API errors with application logs.
            problemDetails.Extensions["traceId"] =
                httpContext.TraceIdentifier;

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken);

            // Inform ASP.NET Core that the exception
            // has been handled successfully.
            return true;
        }
    }
}