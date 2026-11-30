using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Application.Services;

public sealed class ReturnEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly TimeProvider _timeProvider;

    public ReturnEquipmentService(
        IBorrowingRepository borrowingRepository,
        IEquipmentRepository? unused = null,
        TimeProvider? timeProvider = null)
    {
        _borrowingRepository = borrowingRepository;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task ReturnEquipmentAsync(Guid borrowingId, CancellationToken cancellationToken = default) =>
        _borrowingRepository.ReturnAsync(borrowingId, BorrowingRules.GetLocalToday(_timeProvider), cancellationToken);
}
