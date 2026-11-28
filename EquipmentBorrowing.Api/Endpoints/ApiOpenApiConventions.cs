using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Api.Endpoints;

internal static class ApiOpenApiConventions
{
    public static RouteHandlerBuilder DocumentServerError(this RouteHandlerBuilder endpoint) =>
        endpoint.Produces<ApiErrorDto>(StatusCodes.Status500InternalServerError);
}
