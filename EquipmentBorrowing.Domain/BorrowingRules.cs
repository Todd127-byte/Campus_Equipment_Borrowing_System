namespace EquipmentBorrowing.Domain;

public static class BorrowingRules
{
    public const int MaximumActiveBorrowings = 3;

    /// <summary>
    /// Borrowing dates are local calendar dates stored at UTC midnight. Do not convert
    /// these values between time zones; their date component is the user-visible date.
    /// </summary>
    public static DateTime NormalizeLocalCalendarDate(DateTime value) =>
        DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

    public static DateTime LocalToday => GetLocalToday(TimeProvider.System);

    public static DateTime GetLocalToday(TimeProvider timeProvider) =>
        NormalizeLocalCalendarDate(timeProvider.GetLocalNow().DateTime);

    public static bool IsExpectedReturnDateValid(DateTime expectedReturnDate) =>
        IsExpectedReturnDateValid(expectedReturnDate, TimeProvider.System);

    public static bool IsExpectedReturnDateValid(DateTime expectedReturnDate, TimeProvider timeProvider) =>
        expectedReturnDate.Date > timeProvider.GetLocalNow().Date;
}
