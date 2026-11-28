using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Api.Middleware;

public sealed class ApiStatusCodeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (context.Response.HasStarted || context.Response.ContentLength is not null)
        {
            return;
        }

        var error = context.Response.StatusCode switch
        {
            404 => new ApiErrorDto("not_found", "The requested route or resource was not found."),
            405 => new ApiErrorDto("method_not_allowed", "This HTTP method is not supported for the requested route."),
            _ => null
        };

        if (error is not null)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(error, context.RequestAborted);
        }
    }
}
