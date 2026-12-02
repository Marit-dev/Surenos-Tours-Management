using Microsoft.AspNetCore.Mvc;
using SurenosTours.Application.Security;

namespace SurenosTours.Api.Security;

internal static class ApiResults
{
    public static IResult From<T>(SecurityResult<T> result, bool noContent = false, string? location = null)
    {
        if (result.Failure is { } failure)
        {
            var status = failure.Kind switch
            {
                SecurityError.Validation => 400,
                SecurityError.InvalidCredentials => 401,
                SecurityError.Forbidden => 403,
                SecurityError.NotFound => 404,
                _ => 409
            };
            return Results.Problem(statusCode: status, title: failure.Message,
                extensions: new Dictionary<string, object?> { ["code"] = failure.Code, ["errors"] = failure.Errors });
        }
        if (noContent) return Results.NoContent();
        return location is null ? Results.Ok(result.Value) : Results.Created(location, result.Value);
    }
}
