namespace EquipmentBorrowing.Desktop.Services;

public sealed class ApiOutcomeUnknownException(string message, Exception? inner = null)
    : Exception(message, inner);
