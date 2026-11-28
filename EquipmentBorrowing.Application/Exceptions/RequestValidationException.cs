namespace EquipmentBorrowing.Application.Exceptions;

public sealed class RequestValidationException(string message, Exception? inner = null)
    : InvalidOperationException(message, inner);
