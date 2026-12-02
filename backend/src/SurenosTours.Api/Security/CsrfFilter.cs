using Microsoft.AspNetCore.Antiforgery;

namespace SurenosTours.Api.Security;

internal sealed class CsrfFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method) && !HttpMethods.IsHead(context.HttpContext.Request.Method) &&
            !HttpMethods.IsOptions(context.HttpContext.Request.Method))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem(statusCode: 403, title: "La validación CSRF no fue satisfactoria.",
                    extensions: new Dictionary<string, object?> { ["code"] = "csrf_invalid" });
            }
        }
        return await next(context);
    }
}
