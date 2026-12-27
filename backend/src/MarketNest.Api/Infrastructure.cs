using MarketNest.Application;
using MarketNest.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Api;

public static class RateLimits
{
    public const string Auth = "auth";
}

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw new UnauthorizedException("Sign in to continue.");
}

/// <summary>Maps application exceptions to RFC 7807 problem responses.</summary>
public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            DomainException => (StatusCodes.Status400BadRequest, "Request could not be completed"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (0, ""),
        };
        if (status == 0) return false; // Unknown errors fall through to the default 500 handler.

        http.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = exception is DbUpdateConcurrencyException
                    ? "This record was changed by someone else. Reload and try again."
                    : exception.Message,
            },
        });
    }
}
