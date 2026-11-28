namespace EquipmentBorrowing.Desktop.Services;

public sealed class ApiConnectionException(string message, Exception? inner = null)
    : Exception(message, inner);
