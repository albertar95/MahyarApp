using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.ErrorHandling
{
    /// <summary>
    /// Maps exceptions to ProblemDetails (application/problem+json, ADR-003 point 4).
    /// The exception message is never written to the response; "detail" is omitted.
    /// </summary>
    public sealed class ProblemDetailsExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problemDetails;
        private readonly ILogger<ProblemDetailsExceptionHandler> _logger;

        public ProblemDetailsExceptionHandler(
            IProblemDetailsService problemDetails,
            ILogger<ProblemDetailsExceptionHandler> logger)
        {
            _problemDetails = problemDetails;
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            // Order matters: ValidationException is an ArgumentException and ConflictException is an InvalidOperationException.
            var (status, code) = exception switch
            {
                ValidationException validation => (StatusCodes.Status400BadRequest, validation.Code),
                BadHttpRequestException => (StatusCodes.Status400BadRequest, "validation.invalid_request"),
                ArgumentException => (StatusCodes.Status400BadRequest, "validation.invalid_argument"),
                ConflictException conflict => (StatusCodes.Status409Conflict, conflict.Code),
                InvalidOperationException => (StatusCodes.Status409Conflict, "conflict.invalid_operation"),
                NotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Code),
                IdentityProviderUnavailableException => (StatusCodes.Status503ServiceUnavailable, "identity.provider_unavailable"),
                _ => (StatusCodes.Status500InternalServerError, "server.error"),
            };

            if (status == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(
                    exception,
                    "Unhandled exception for {Method} {Path}.",
                    httpContext.Request.Method,
                    httpContext.Request.Path.Value);
            }

            var problem = new ProblemDetails
            {
                Status = status,
                Title = TitleFor(status),
                Instance = httpContext.Request.Path.Value,
            };
            problem.Extensions["code"] = code;
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            httpContext.Response.StatusCode = status;
            await _problemDetails.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
            });

            return true;
        }

        private static string TitleFor(int status) => status switch
        {
            StatusCodes.Status400BadRequest => "Bad Request",
            StatusCodes.Status404NotFound => "Not Found",
            StatusCodes.Status409Conflict => "Conflict",
            StatusCodes.Status503ServiceUnavailable => "Service Unavailable",
            _ => "Internal Server Error",
        };
    }
}
