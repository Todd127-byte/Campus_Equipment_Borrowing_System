namespace EquipmentBorrowing.Contracts;

public sealed record BorrowingDto(
    string Id,
    string StudentId,
    string EquipmentId,
    DateOnly BorrowedDate,
    DateOnly ExpectedReturnDate,
    DateOnly? ReturnedDate,
    string Status,
    string StudentNumber,
    string StudentName,
    string EquipmentCode,
    string EquipmentName);

public sealed record CreateBorrowingRequest(
    string? StudentId,
    string? EquipmentId,
    string? ExpectedReturnDate);

public sealed record CreateCheckoutRequest(
    string? StudentId,
    IReadOnlyList<string>? EquipmentIds,
    string? ExpectedReturnDate);

public sealed record CheckoutResponse(IReadOnlyList<BorrowingDto> Borrowings);

public sealed record ReturnBorrowingRequest;
