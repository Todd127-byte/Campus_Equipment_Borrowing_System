namespace EquipmentBorrowing.Desktop.Services;

public sealed class ApiResponseException(int statusCode, string code, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
