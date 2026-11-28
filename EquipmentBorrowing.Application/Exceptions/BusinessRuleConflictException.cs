namespace EquipmentBorrowing.Application.Exceptions;

public sealed class BusinessRuleConflictException(string message, Exception? inner = null)
    : InvalidOperationException(message, inner);
