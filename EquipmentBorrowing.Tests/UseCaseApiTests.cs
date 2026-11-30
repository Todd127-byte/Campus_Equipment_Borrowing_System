using System.Net;
using System.Net.Http.Json;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Tests;

public sealed class UseCaseApiTests
{
    [PostgreSqlFact]
    [Trait("TC6", "U01")]
    public async Task TC6_U01_catalog_returns_exact_fixture_and_empty_catalog()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var initial = await session.Client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment");
        Assert.NotNull(initial);
        Assert.Equal(7, initial.Length);
        Assert.Equal(
            new[] { "EQ-001", "EQ-002", "EQ-003", "EQ-004", "EQ-005", "EQ-006", "EQ-007" },
            initial.Select(row => row.EquipmentCode).Order(StringComparer.Ordinal));
        Assert.Equal("Camera", Assert.Single(initial, row => row.EquipmentCode == "EQ-001").Name);
        Assert.False(Assert.Single(initial, row => row.EquipmentCode == "EQ-001").IsAvailable);
        Assert.True(Assert.Single(initial, row => row.EquipmentCode == "EQ-002").IsAvailable);
        Assert.True(Assert.Single(initial, row => row.EquipmentCode == "EQ-003").IsAvailable);
        Assert.False(Assert.Single(initial, row => row.EquipmentCode == "EQ-004").IsAvailable);
        Assert.False(Assert.Single(initial, row => row.EquipmentCode == "EQ-005").IsAvailable);
        Assert.True(Assert.Single(initial, row => row.EquipmentCode == "EQ-006").IsAvailable);
        Assert.True(Assert.Single(initial, row => row.EquipmentCode == "EQ-007").IsAvailable);

        await AcceptanceFixtureData.ClearAsync(session.Contexts);
        var empty = await session.Client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment");
        Assert.NotNull(empty);
        Assert.Empty(empty);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U02")]
    public async Task TC6_U02_available_filter_includes_only_available_fixture_items()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var available = await session.Client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment?available=true");
        Assert.NotNull(available);
        Assert.Equal(new[] { "EQ-002", "EQ-003", "EQ-006", "EQ-007" },
            available.Select(row => row.EquipmentCode).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(available, row => row.EquipmentCode is "EQ-001" or "EQ-004" or "EQ-005");

        await using (var context = await session.Contexts.CreateDbContextAsync())
        {
            foreach (var item in await context.Equipment.ToListAsync())
            {
                item.MarkAsBorrowed();
            }
            await context.SaveChangesAsync();
        }

        var none = await session.Client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment?available=true");
        Assert.NotNull(none);
        Assert.Empty(none);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U03")]
    public async Task TC6_U03_single_checkout_returns_location_and_persists_item()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-400");
        var equipmentId = await EquipmentIdAsync(session.Client, "EQ-002");
        var request = new CreateBorrowingRequest(
            studentId,
            equipmentId,
            AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd"));

        using var created = await session.Client.PostAsJsonAsync("/api/v1/borrowings", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var borrowing = await created.Content.ReadFromJsonAsync<BorrowingDto>();
        Assert.NotNull(borrowing);
        Assert.Equal(studentId, borrowing.StudentId);
        Assert.Equal(equipmentId, borrowing.EquipmentId);
        Assert.Equal("ST-400", borrowing.StudentNumber);
        Assert.Equal("EQ-002", borrowing.EquipmentCode);
        Assert.Equal(FixedReferenceClock.ReferenceDate, borrowing.BorrowedDate);
        Assert.Equal(AcceptanceFixtureData.Date(2).Date, borrowing.ExpectedReturnDate.ToDateTime(TimeOnly.MinValue));
        Assert.Equal("Active", borrowing.Status);

        using var retrieved = await session.Client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, retrieved.StatusCode);
        Assert.Equal(borrowing.Id, (await retrieved.Content.ReadFromJsonAsync<BorrowingDto>())?.Id);

        await using var verification = await session.Contexts.CreateDbContextAsync();
        var persisted = await verification.Borrowings.AsNoTracking().SingleAsync(row => row.Id == Guid.Parse(borrowing.Id));
        Assert.Equal(int.Parse(studentId), persisted.StudentId);
        Assert.Equal(int.Parse(equipmentId), persisted.EquipmentId);
        Assert.Equal(BorrowingStatus.Active, persisted.Status);
        Assert.False((await verification.Equipment.AsNoTracking().SingleAsync(row => row.Id == int.Parse(equipmentId))).IsAvailable);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U04")]
    public async Task TC6_U04_active_borrowings_have_expected_members_and_exclude_returned_item()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var active = await session.Client.GetFromJsonAsync<BorrowingDto[]>("/api/v1/borrowings?status=Active");
        Assert.NotNull(active);
        Assert.Equal(3, active.Length);
        Assert.Equal(
            new[] { "EQ-001/ST-100", "EQ-004/ST-300", "EQ-005/ST-300" },
            active.Select(row => $"{row.EquipmentCode}/{row.StudentNumber}").Order(StringComparer.Ordinal));
        Assert.DoesNotContain(active, row => row.EquipmentCode == "EQ-003");
        Assert.All(active, row => Assert.Equal("Active", row.Status));
    }

    [PostgreSqlFact]
    [Trait("TC6", "U05")]
    public async Task TC6_U05_return_keeps_identity_history_and_repeat_is_unchanged()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-100");
        var history = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{studentId}/borrowings");
        Assert.NotNull(history);
        var original = Assert.Single(history, row => row.EquipmentCode == "EQ-001");

        using var returned = await session.Client.PostAsJsonAsync(
            $"/api/v1/borrowings/{original.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        var updated = await returned.Content.ReadFromJsonAsync<BorrowingDto>();
        Assert.NotNull(updated);
        Assert.Equal(original.Id, updated.Id);
        Assert.Equal("Returned", updated.Status);
        Assert.Equal(FixedReferenceClock.ReferenceDate, updated.ReturnedDate);

        using var repeated = await session.Client.PostAsJsonAsync(
            $"/api/v1/borrowings/{original.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);

        using var verification = await session.Contexts.CreateDbContextAsync();
        var persisted = await verification.Borrowings.AsNoTracking().SingleAsync(row => row.Id == Guid.Parse(original.Id));
        Assert.Equal(BorrowingStatus.Returned, persisted.Status);
        Assert.Equal(AcceptanceFixtureData.Date(0), persisted.ActualReturnDate);
        Assert.True((await verification.Equipment.AsNoTracking().SingleAsync(row => row.EquipmentIdentifier == "EQ-001")).IsAvailable);
        Assert.Equal(2, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(studentId)));
    }

    [PostgreSqlFact]
    [Trait("TC6", "U06")]
    public async Task TC6_U06_multi_item_checkout_persists_both_items_atomically()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-400");
        var equipmentIds = new[]
        {
            await EquipmentIdAsync(session.Client, "EQ-002"),
            await EquipmentIdAsync(session.Client, "EQ-006")
        };
        using var response = await session.Client.PostAsJsonAsync("/api/v1/checkout-requests", new CreateCheckoutRequest(
            studentId,
            equipmentIds,
            AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CheckoutResponse>();
        Assert.NotNull(body);
        Assert.Equal(2, body.Borrowings.Count);
        Assert.All(body.Borrowings, row =>
        {
            Assert.Equal(studentId, row.StudentId);
            Assert.Equal("Active", row.Status);
            Assert.Equal(FixedReferenceClock.ReferenceDate, row.BorrowedDate);
        });
        Assert.Equal(equipmentIds.Order(StringComparer.Ordinal), body.Borrowings.Select(row => row.EquipmentId).Order(StringComparer.Ordinal));

        await using var verification = await session.Contexts.CreateDbContextAsync();
        var persisted = await verification.Borrowings.AsNoTracking()
            .Where(row => body.Borrowings.Select(item => Guid.Parse(item.Id)).Contains(row.Id))
            .ToListAsync();
        var equipmentIdNumbers = equipmentIds.Select(int.Parse).ToArray();
        Assert.Equal(2, persisted.Count);
        Assert.Single(persisted.Select(row => row.CheckoutBatchId).Distinct());
        Assert.All(await verification.Equipment.AsNoTracking()
            .Where(row => equipmentIdNumbers.Contains(row.Id))
            .ToListAsync(), row => Assert.False(row.IsAvailable));
    }

    [PostgreSqlFact]
    [Trait("TC6", "U07")]
    public async Task TC6_U07_student_history_has_relationships_and_distinguishes_empty_from_missing()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var adaId = await StudentIdAsync(session.Client, "ST-100");
        using var adaResponse = await session.Client.GetAsync($"/api/v1/students/{adaId}");
        Assert.Equal(HttpStatusCode.OK, adaResponse.StatusCode);
        Assert.Equal(adaId, (await adaResponse.Content.ReadFromJsonAsync<StudentDto>())?.Id);

        var adaHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{adaId}/borrowings");
        Assert.NotNull(adaHistory);
        Assert.Equal(2, adaHistory.Length);
        Assert.Contains(adaHistory, row => row.EquipmentCode == "EQ-001" && row.Status == "Active" && row.BorrowedDate == FixedReferenceClock.ReferenceDate.AddDays(-9));
        Assert.Contains(adaHistory, row => row.EquipmentCode == "EQ-003" && row.Status == "Returned" && row.ReturnedDate == FixedReferenceClock.ReferenceDate.AddDays(-2));

        var daniId = await StudentIdAsync(session.Client, "ST-400");
        var noHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{daniId}/borrowings");
        Assert.NotNull(noHistory);
        Assert.Empty(noHistory);
        using var missing = await session.Client.GetAsync("/api/v1/students/2147483647/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U08")]
    public async Task TC6_U08_equipment_history_has_relationships_and_distinguishes_empty_from_missing()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var cameraId = await EquipmentIdAsync(session.Client, "EQ-001");
        using var cameraResponse = await session.Client.GetAsync($"/api/v1/equipment/{cameraId}");
        Assert.Equal(HttpStatusCode.OK, cameraResponse.StatusCode);
        Assert.Equal("EQ-001", (await cameraResponse.Content.ReadFromJsonAsync<EquipmentDto>())?.EquipmentCode);
        var cameraHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/equipment/{cameraId}/borrowings");
        Assert.NotNull(cameraHistory);
        var active = Assert.Single(cameraHistory);
        Assert.Equal("ST-100", active.StudentNumber);
        Assert.Equal("Active", active.Status);

        var projectorId = await EquipmentIdAsync(session.Client, "EQ-003");
        var projectorHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/equipment/{projectorId}/borrowings");
        Assert.NotNull(projectorHistory);
        Assert.Equal("ST-100", Assert.Single(projectorHistory).StudentNumber);
        Assert.Equal("Returned", projectorHistory[0].Status);

        var laptopId = await EquipmentIdAsync(session.Client, "EQ-002");
        var noHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/equipment/{laptopId}/borrowings");
        Assert.NotNull(noHistory);
        Assert.Empty(noHistory);
        using var missing = await session.Client.GetAsync("/api/v1/equipment/2147483647/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U09")]
    public async Task TC6_U09_search_filters_both_sorts_and_id_tiebreak_are_correct()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var byName = await SearchAsync(session.Client, "search=ada");
        Assert.Equal(new[] { "EQ-001", "EQ-003" }, byName.Select(row => row.EquipmentCode).Order(StringComparer.Ordinal));
        var byNumber = await SearchAsync(session.Client, "search=st-10");
        Assert.Equal(new[] { "EQ-001", "EQ-003" }, byNumber.Select(row => row.EquipmentCode).Order(StringComparer.Ordinal));
        var byEquipmentName = await SearchAsync(session.Client, "search=micro");
        Assert.Equal("EQ-005", Assert.Single(byEquipmentName).EquipmentCode);

        Assert.Equal(3, (await SearchAsync(session.Client, "status=Active")).Length);
        Assert.Equal("Returned", Assert.Single(await SearchAsync(session.Client, "status=Returned")).Status);
        Assert.Equal(4, (await SearchAsync(session.Client, "status=All")).Length);
        Assert.Equal(2, (await SearchAsync(session.Client, "search=cara&status=Active")).Length);
        Assert.Empty(await SearchAsync(session.Client, "search=does-not-exist"));

        var rows = await SearchAsync(session.Client, "status=All");
        Assert.Equal(SortedIds(rows, row => row.BorrowedDate, descending: false),
            (await SearchAsync(session.Client, "sort=borrowedDate&direction=asc")).Select(row => row.Id));
        Assert.Equal(SortedIds(rows, row => row.BorrowedDate, descending: true),
            (await SearchAsync(session.Client, "sort=borrowedDate&direction=desc")).Select(row => row.Id));
        Assert.Equal(SortedIds(rows, row => row.ExpectedReturnDate, descending: false),
            (await SearchAsync(session.Client, "sort=expectedReturnDate&direction=asc")).Select(row => row.Id));
        var expectedDescending = SortedIds(rows, row => row.ExpectedReturnDate, descending: true);
        var actualDescending = await SearchAsync(session.Client, "sort=expectedReturnDate&direction=desc");
        Assert.Equal(expectedDescending, actualDescending.Select(row => row.Id));
        Assert.Equal(actualDescending.Select(row => row.Id),
            (await SearchAsync(session.Client, "sort=expectedReturnDate&direction=desc")).Select(row => row.Id));
    }

    [PostgreSqlFact]
    [Trait("TC6", "U12")]
    public async Task TC6_U12_student_registration_returns_default_location_and_durable_row()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest("ST-500", "Eli Reyes", "eli@example.edu"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<StudentDto>();
        Assert.NotNull(created);
        Assert.True(created.IsEligible);
        Assert.Equal("ST-500", created.StudentNumber);
        Assert.Equal("Eli Reyes", created.FullName);
        using var retrieved = await session.Client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, retrieved.StatusCode);
        Assert.Equal(created.Id, (await retrieved.Content.ReadFromJsonAsync<StudentDto>())?.Id);

        await using var verification = await session.Contexts.CreateDbContextAsync();
        var row = await verification.Students.AsNoTracking().SingleAsync(item => item.Id == int.Parse(created.Id));
        Assert.Equal("ST-500", row.InstitutionalStudentNumber);
        Assert.True(row.IsAllowedToBorrow);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U13")]
    public async Task TC6_U13_student_search_and_update_preserve_identity_and_history()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-100");
        var matches = await session.Client.GetFromJsonAsync<StudentDto[]>("/api/v1/students?search=ST-100");
        Assert.NotNull(matches);
        Assert.Equal(studentId, Assert.Single(matches).Id);
        var noMatches = await session.Client.GetFromJsonAsync<StudentDto[]>("/api/v1/students?search=no-match");
        Assert.NotNull(noMatches);
        Assert.Empty(noMatches);

        var originalHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{studentId}/borrowings");
        Assert.NotNull(originalHistory);
        var originalIds = originalHistory.Select(row => row.Id).Order(StringComparer.Ordinal).ToArray();
        using var updated = await session.Client.PutAsJsonAsync(
            $"/api/v1/students/{studentId}",
            new UpdateStudentRequest("ST-100", "Ada Updated", "ada.updated@example.edu"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var changed = await updated.Content.ReadFromJsonAsync<StudentDto>();
        Assert.NotNull(changed);
        Assert.Equal(studentId, changed.Id);
        Assert.Equal("Ada Updated", changed.FullName);
        Assert.Equal("ada.updated@example.edu", changed.Contact);

        var updatedHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{studentId}/borrowings");
        Assert.NotNull(updatedHistory);
        Assert.Equal(originalIds, updatedHistory.Select(row => row.Id).Order(StringComparer.Ordinal));
        Assert.All(updatedHistory, row => Assert.Equal("Ada Updated", row.StudentName));
        await using var verification = await session.Contexts.CreateDbContextAsync();
        Assert.Equal(originalIds.Length, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(studentId)));
        Assert.Equal("Ada Updated", (await verification.Students.AsNoTracking().SingleAsync(row => row.Id == int.Parse(studentId))).Name);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U14")]
    public async Task TC6_U14_restriction_blocks_new_borrowing_but_allows_return_and_reenable()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var adaId = await StudentIdAsync(session.Client, "ST-100");
        var laptopId = await EquipmentIdAsync(session.Client, "EQ-002");
        var adaHistory = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/students/{adaId}/borrowings");
        Assert.NotNull(adaHistory);
        var camera = Assert.Single(adaHistory, row => row.EquipmentCode == "EQ-001");

        using var restricted = await session.Client.PatchAsJsonAsync(
            $"/api/v1/students/{adaId}/eligibility",
            new UpdateEligibilityRequest(false));
        Assert.Equal(HttpStatusCode.OK, restricted.StatusCode);
        Assert.False((await restricted.Content.ReadFromJsonAsync<StudentDto>())?.IsEligible);
        using var denied = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(adaId, laptopId, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);

        using var returned = await session.Client.PostAsJsonAsync(
            $"/api/v1/borrowings/{camera.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        Assert.Equal("Returned", (await returned.Content.ReadFromJsonAsync<BorrowingDto>())?.Status);
        using var reenabled = await session.Client.PatchAsJsonAsync(
            $"/api/v1/students/{adaId}/eligibility",
            new UpdateEligibilityRequest(true));
        Assert.Equal(HttpStatusCode.OK, reenabled.StatusCode);
        Assert.True((await reenabled.Content.ReadFromJsonAsync<StudentDto>())?.IsEligible);
        using var created = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(adaId, laptopId, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        await using var verification = await session.Contexts.CreateDbContextAsync();
        Assert.Equal(3, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(adaId)));
        Assert.True((await verification.Students.AsNoTracking().SingleAsync(row => row.Id == int.Parse(adaId))).IsAllowedToBorrow);
        Assert.True((await verification.Equipment.AsNoTracking().SingleAsync(row => row.EquipmentIdentifier == "EQ-001")).IsAvailable);
        Assert.False((await verification.Equipment.AsNoTracking().SingleAsync(row => row.EquipmentIdentifier == "EQ-002")).IsAvailable);
    }

    [PostgreSqlFact]
    [Trait("TC6", "U15")]
    public async Task TC6_U15_equipment_registration_returns_default_and_rejects_duplicate()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest("EQ-008", "Tripod Stand", "Portable"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.NotNull(created);
        Assert.True(created.IsAvailable);
        using var retrieved = await session.Client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, retrieved.StatusCode);
        Assert.Equal(created.Id, (await retrieved.Content.ReadFromJsonAsync<EquipmentDto>())?.Id);

        using var duplicate = await session.Client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest(" eq-001 ", "Duplicate camera", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await using var verification = await session.Contexts.CreateDbContextAsync();
        Assert.Single(await verification.Equipment.AsNoTracking().Where(row => row.EquipmentIdentifier == "EQ-008").ToListAsync());
        Assert.Equal(8, await verification.Equipment.AsNoTracking().CountAsync());
    }

    [PostgreSqlFact]
    [Trait("TC6", "U16")]
    public async Task TC6_U16_equipment_update_preserves_availability_identity_and_history()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var cameraId = await EquipmentIdAsync(session.Client, "EQ-001");
        var historyBefore = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/equipment/{cameraId}/borrowings");
        Assert.NotNull(historyBefore);
        var borrowingId = Assert.Single(historyBefore).Id;

        using var updated = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new UpdateEquipmentRequest("EQ-001", "Camera Updated", "Updated description"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var changed = await updated.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.NotNull(changed);
        Assert.Equal(cameraId, changed.Id);
        Assert.Equal("Camera Updated", changed.Name);
        Assert.False(changed.IsAvailable);

        var historyAfter = await session.Client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/equipment/{cameraId}/borrowings");
        Assert.NotNull(historyAfter);
        Assert.Equal(borrowingId, Assert.Single(historyAfter).Id);
        await using var verification = await session.Contexts.CreateDbContextAsync();
        var item = await verification.Equipment.AsNoTracking().SingleAsync(row => row.Id == int.Parse(cameraId));
        Assert.False(item.IsAvailable);
        Assert.Equal("Camera Updated", item.Name);
        Assert.Equal(1, await verification.Borrowings.AsNoTracking().CountAsync(row => row.EquipmentId == item.Id));
    }

    private static async Task<string> StudentIdAsync(HttpClient client, string studentNumber)
    {
        var students = await client.GetFromJsonAsync<StudentDto[]>("/api/v1/students");
        Assert.NotNull(students);
        return Assert.Single(students, row => row.StudentNumber == studentNumber).Id;
    }

    private static async Task<string> EquipmentIdAsync(HttpClient client, string equipmentCode)
    {
        var equipment = await client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment");
        Assert.NotNull(equipment);
        return Assert.Single(equipment, row => row.EquipmentCode == equipmentCode).Id;
    }

    private static async Task<BorrowingDto[]> SearchAsync(HttpClient client, string query)
    {
        var rows = await client.GetFromJsonAsync<BorrowingDto[]>($"/api/v1/borrowings?{query}");
        Assert.NotNull(rows);
        return rows;
    }

    private static string[] SortedIds(
        IEnumerable<BorrowingDto> rows,
        Func<BorrowingDto, DateOnly> dateSelector,
        bool descending)
    {
        var ordered = descending
            ? rows.OrderByDescending(dateSelector)
            : rows.OrderBy(dateSelector);
        return ordered.ThenBy(row => Guid.Parse(row.Id).ToString("N"), StringComparer.Ordinal)
            .Select(row => row.Id)
            .ToArray();
    }
}
