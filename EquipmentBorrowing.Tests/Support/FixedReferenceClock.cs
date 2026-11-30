namespace EquipmentBorrowing.Tests.Support;

internal sealed class FixedReferenceClock : TimeProvider
{
    public static readonly DateOnly ReferenceDate = new(2026, 11, 15);
    public static readonly TimeZoneInfo ManilaTimeZone = TimeZoneInfo.CreateCustomTimeZone(
        "Asia/Manila",
        TimeSpan.FromHours(8),
        "Asia/Manila",
        "Asia/Manila");

    private readonly DateTimeOffset _instant = new(
        ReferenceDate.ToDateTime(new TimeOnly(12, 0)),
        TimeSpan.FromHours(8));

    public override DateTimeOffset GetUtcNow() => _instant.ToUniversalTime();

    public override TimeZoneInfo LocalTimeZone => ManilaTimeZone;
}
