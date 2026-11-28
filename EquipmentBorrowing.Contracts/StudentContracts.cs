namespace EquipmentBorrowing.Contracts;

public sealed record StudentDto(
    string Id,
    string StudentNumber,
    string FullName,
    string? Contact,
    bool IsEligible);

public sealed record CreateStudentRequest(
    string? StudentNumber,
    string? FullName,
    string? Contact);

public sealed record UpdateStudentRequest(
    string? StudentNumber,
    string? FullName,
    string? Contact);

public sealed record UpdateEligibilityRequest(bool? IsEligible);
