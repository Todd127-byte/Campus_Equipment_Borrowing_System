namespace EquipmentBorrowing.Api.Infrastructure;

public sealed class ApiRequestException(int statusCode, string code, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
