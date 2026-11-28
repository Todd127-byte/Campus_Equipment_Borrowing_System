namespace EquipmentBorrowing.Application.Exceptions;

public sealed class ResourceNotFoundException(string message, Exception? inner = null)
    : InvalidOperationException(message, inner);
