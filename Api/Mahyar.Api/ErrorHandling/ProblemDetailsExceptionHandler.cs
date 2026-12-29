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
                AuthenticationFailedException authentication => (StatusCodes.Status401Unauthorized, authentication.Code),
                ValidationException validation => (StatusCodes.Status400BadRequest, validation.Code),
                BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } => (StatusCodes.Status413PayloadTooLarge, "validation.request_too_large"),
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
                httpContext.RequestServices.GetService<Mahyar.Api.Operations.MahyarMetrics>()?.UnhandledError();
                _logger.LogError(
                    exception,
                    "Unhandled exception for {Method} {Path}.",
                    httpContext.Request.Method,
                    httpContext.Request.Path.Value);
            }

            await WriteProblemAsync(httpContext, status, code, _problemDetails);

            return true;
        }

        /// <summary>Writes a ProblemDetails response with the stable "code" and "traceId" members; never any exception text.</summary>
        public static async ValueTask WriteProblemAsync(HttpContext httpContext, int status, string code, IProblemDetailsService? problemDetails = null)
        {
            var service = problemDetails ?? httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();

            var problem = new ProblemDetails
            {
                Status = status,
                Title = TitleFor(status, Language(httpContext)),
                Instance = httpContext.Request.Path.Value,
            };
            problem.Extensions["code"] = code;
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            httpContext.Response.StatusCode = status;
            httpContext.Response.Headers.ContentLanguage = Language(httpContext);
            await service.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
            });
        }

        /// <summary>
        /// F22: the title is in Persian when the first language the client asks for (highest quality first) is Persian,
        /// and in English otherwise. The stable "code" member is what clients should translate in detail.
        /// </summary>
        public static string Language(HttpContext httpContext)
        {
            var languages = httpContext.Request.GetTypedHeaders().AcceptLanguage;
            foreach (var language in languages.OrderByDescending(l => l.Quality ?? 1.0))
            {
                var value = language.Value.Value ?? string.Empty;
                if (value.StartsWith("fa", StringComparison.OrdinalIgnoreCase))
                    return "fa";

                if (value.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    return "en";
            }

            return "en";
        }

        public static string TitleFor(int status, string language = "en") =>
            language == "fa"
                ? status switch
                {
                    StatusCodes.Status400BadRequest => "درخواست نامعتبر",
                    StatusCodes.Status401Unauthorized => "نیاز به ورود",
                    StatusCodes.Status403Forbidden => "دسترسی مجاز نیست",
                    StatusCodes.Status404NotFound => "پیدا نشد",
                    StatusCodes.Status409Conflict => "تداخل",
                    StatusCodes.Status413PayloadTooLarge => "حجم درخواست بیش از حد مجاز است",
                    StatusCodes.Status429TooManyRequests => "تعداد درخواست‌ها بیش از حد مجاز است",
                    StatusCodes.Status503ServiceUnavailable => "سرویس در دسترس نیست",
                    _ => "خطای داخلی سرور",
                }
                : status switch
                {
                    StatusCodes.Status400BadRequest => "Bad Request",
                    StatusCodes.Status401Unauthorized => "Unauthorized",
                    StatusCodes.Status403Forbidden => "Forbidden",
                    StatusCodes.Status404NotFound => "Not Found",
                    StatusCodes.Status409Conflict => "Conflict",
                    StatusCodes.Status413PayloadTooLarge => "Payload Too Large",
                    StatusCodes.Status429TooManyRequests => "Too Many Requests",
                    StatusCodes.Status503ServiceUnavailable => "Service Unavailable",
                    _ => "Internal Server Error",
                };
    }
}
