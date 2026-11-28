using EquipmentBorrowing.Api.Infrastructure;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Api.Middleware;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected; there is no response to send.
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var (status, code, message) = exception switch
            {
                ApiRequestException request => (request.StatusCode, request.Code, request.Message),
                RequestValidationException validation => (400, "validation_error", validation.Message),
                ResourceNotFoundException missing => (404, "not_found", missing.Message),
                BusinessRuleConflictException conflict => (409, "conflict", conflict.Message),
                OperationOutcomeUnknownException => (500, "outcome_unknown", "The request may have completed. Refresh the current records before retrying."),
                OperationNotCommittedException => (500, "operation_not_committed", "The request was not committed. Refresh the current records before retrying."),
                _ => (500, "server_error", "The server could not complete the request. Try again after checking the service status.")
            };

            if (status >= 500)
            {
                logger.LogError(exception, "API request failed with {ErrorCode}.", code);
            }

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new ApiErrorDto(code, message), context.RequestAborted);
        }
    }
}
