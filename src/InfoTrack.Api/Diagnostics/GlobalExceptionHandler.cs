using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InfoTrack.Api.Diagnostics;

/// <summary>
/// Boundary exception handler. Maps unhandled exceptions to RFC 9457 ProblemDetails responses
/// and logs them. Exception detail is only surfaced to clients in development.
/// </summary>
internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        Log.UnhandledException(logger, exception, httpContext.Request.Path);

        // 499 (non-standard) signals the client disconnected before the response completed.
        const int clientClosedRequest = 499;

        var (status, title) = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            OperationCanceledException => (clientClosedRequest, "Request cancelled"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred"),
        };

        httpContext.Response.StatusCode = status;

        // Echo the message for client errors and (in dev) server errors; otherwise stay generic.
        var detail = status < StatusCodes.Status500InternalServerError || environment.IsDevelopment()
            ? exception.Message
            : null;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                Detail = detail,
            },
        });
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception processing {Path}")]
        public static partial void UnhandledException(ILogger logger, Exception exception, string path);
    }
}
