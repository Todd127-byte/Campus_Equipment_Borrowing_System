namespace EquipmentBorrowing.Contracts;

public sealed record EquipmentDto(
    string Id,
    string EquipmentCode,
    string Name,
    string? Description,
    bool IsAvailable);

public sealed record CreateEquipmentRequest(
    string? EquipmentCode,
    string? Name,
    string? Description);

public sealed record UpdateEquipmentRequest(
    string? EquipmentCode,
    string? Name,
    string? Description);
