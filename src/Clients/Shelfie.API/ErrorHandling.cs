using Microsoft.AspNetCore.Diagnostics;
using Shelfie.Contracts.Exceptions;

namespace Shelfie.API;

/// <summary>Maps expected domain failures to HTTP problem responses.</summary>
public sealed class ShelfieExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Not signed in"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            RuleViolationException => (StatusCodes.Status422UnprocessableEntity, "Rule violation"),
            _ => (0, ""),
        };
        if (status == 0) return false; // unexpected: let the default handler produce a 500

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message },
        });
    }
}
