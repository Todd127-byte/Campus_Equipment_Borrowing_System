using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Tests.Support;

internal static class AcceptanceFixtureData
{
    public static DateTime Date(int offsetDays) =>
        BorrowingRules.NormalizeLocalCalendarDate(
            FixedReferenceClock.ReferenceDate.AddDays(offsetDays).ToDateTime(TimeOnly.MinValue));

    public static async Task ResetAndSeedAsync(IDbContextFactory<EquipmentBorrowingDbContext> factory)
    {
        await using var context = await factory.CreateDbContextAsync();
        await context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"Borrowings\", \"Equipment\", \"Students\" RESTART IDENTITY CASCADE;");

        var ada = new Student("ST-100", "Ada Cruz");
        var ben = new Student(0, "ST-200", "Ben Diaz", null, false);
        var cara = new Student("ST-300", "Cara Lim");
        var dani = new Student("ST-400", "Dani Ong");
        context.Students.AddRange(ada, ben, cara, dani);

        var camera = new Equipment("EQ-001", "Camera");
        var laptop = new Equipment("EQ-002", "Laptop");
        var projector = new Equipment("EQ-003", "Projector");
        var tablet = new Equipment("EQ-004", "Tablet");
        var microphone = new Equipment("EQ-005", "Microphone");
        var tripod = new Equipment("EQ-006", "Tripod");
        var speaker = new Equipment("EQ-007", "Speaker");
        camera.MarkAsBorrowed();
        tablet.MarkAsBorrowed();
        microphone.MarkAsBorrowed();
        context.Equipment.AddRange(camera, laptop, projector, tablet, microphone, tripod, speaker);
        await context.SaveChangesAsync();

        context.Borrowings.AddRange(
            new Borrowing(ada.Id, camera.Id, Date(-9), Date(-1)),
            new Borrowing(cara.Id, tablet.Id, Date(-7), Date(2)),
            new Borrowing(cara.Id, microphone.Id, Date(-7), Date(2)));
        var returnedProjector = new Borrowing(ada.Id, projector.Id, Date(-8), Date(2));
        returnedProjector.MarkAsReturned(Date(-2));
        context.Borrowings.Add(returnedProjector);
        await context.SaveChangesAsync();
    }

    public static Task ClearAsync(IDbContextFactory<EquipmentBorrowingDbContext> factory) => ClearCoreAsync(factory);

    private static async Task ClearCoreAsync(IDbContextFactory<EquipmentBorrowingDbContext> factory)
    {
        await using var context = await factory.CreateDbContextAsync();
        await context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"Borrowings\", \"Equipment\", \"Students\" RESTART IDENTITY CASCADE;");
    }
}
