using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Application.Services;

public sealed class BorrowEquipmentService(
    IStudentRepository studentRepository,
    IEquipmentRepository equipmentRepository,
    IBorrowingRepository borrowingRepository,
    TimeProvider? timeProvider = null)
{
    public async Task<Guid> BorrowEquipmentAsync(
        int studentId,
        int equipmentId,
        DateTime expectedReturnDate,
        CancellationToken cancellationToken = default)
    {
        var ids = await CheckoutAsync(studentId, [equipmentId], expectedReturnDate, multiple: false, cancellationToken);
        return ids[0];
    }

    public Task<IReadOnlyList<Guid>> BorrowMultipleEquipmentAsync(
        int studentId,
        IReadOnlyList<int> equipmentIds,
        DateTime expectedReturnDate,
        CancellationToken cancellationToken = default) =>
        CheckoutAsync(studentId, equipmentIds, expectedReturnDate, multiple: true, cancellationToken);

    private async Task<IReadOnlyList<Guid>> CheckoutAsync(
        int studentId,
        IReadOnlyList<int> equipmentIds,
        DateTime expectedReturnDate,
        bool multiple,
        CancellationToken cancellationToken)
    {
        if (!BorrowingRules.IsExpectedReturnDateValid(expectedReturnDate, timeProvider ?? TimeProvider.System))
        {
            throw new RequestValidationException("Expected return date must be after today.");
        }

        if (equipmentIds.Count == 0 || (multiple && equipmentIds.Count < 2))
        {
            throw new RequestValidationException("Multiple checkout requires at least two equipment items.");
        }

        if (equipmentIds.Distinct().Count() != equipmentIds.Count)
        {
            throw new RequestValidationException("Select each equipment item only once.");
        }

        var student = await studentRepository.GetByIdAsync(studentId, cancellationToken)
            ?? throw new ResourceNotFoundException("Student does not exist.");
        if (!student.IsAllowedToBorrow)
        {
            throw new BusinessRuleConflictException("Student is not allowed to borrow equipment.");
        }

        foreach (var equipmentId in equipmentIds)
        {
            var equipment = await equipmentRepository.GetByIdAsync(equipmentId, cancellationToken)
                ?? throw new ResourceNotFoundException($"Equipment #{equipmentId} does not exist.");
            if (!equipment.IsAvailable)
            {
                throw new BusinessRuleConflictException($"{equipment.Name} is not available.");
            }
        }

        var activeBorrowings = await borrowingRepository.CountActiveByStudentIdAsync(studentId, cancellationToken);
        if (activeBorrowings + equipmentIds.Count > student.MaximumActiveBorrowings)
        {
            throw new BusinessRuleConflictException("This checkout would exceed the student's maximum of three active borrowings.");
        }

        var expectedReturnUtc = BorrowingRules.NormalizeLocalCalendarDate(expectedReturnDate);
        return await borrowingRepository.CreateCheckoutAsync(
            student.Id,
            equipmentIds,
            expectedReturnUtc,
            cancellationToken);
    }
}
