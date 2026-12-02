using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SurenosTours.Api.Security;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var sql = exception as SqlException ?? exception.InnerException as SqlException;
        var (status, code, title) = exception switch
        {
            BadHttpRequestException => (400, "invalid_request", "La solicitud no es válida."),
            DbUpdateConcurrencyException => (409, "concurrency_conflict", "El registro cambió; vuelva a consultar su estado."),
            _ when sql?.Number is 2601 or 2627 => (409, "security_conflict", "La operación entra en conflicto con el estado actual."),
            _ when sql is not null => (503, "database_unavailable", "El servicio no está disponible temporalmente."),
            _ => (500, "internal_error", "No se pudo completar la solicitud.")
        };
        // Avoid logging request bodies, connection strings or exception messages containing supplied values.
        logger.LogWarning("Request failed with {ExceptionType}; trace {TraceId}", exception.GetType().Name, context.TraceIdentifier);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status, Title = title,
            Extensions = { ["code"] = code, ["traceId"] = context.TraceIdentifier }
        }, options: (System.Text.Json.JsonSerializerOptions?)null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }
}
