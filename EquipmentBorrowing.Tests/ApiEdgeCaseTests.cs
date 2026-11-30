using System.Net;
using System.Net.Http.Json;
using System.Text;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentBorrowing.Tests;

public sealed class ApiEdgeCaseTests
{
    [PostgreSqlFact]
    [Trait("TC6", "E01")]
    public async Task TC6_E01_normalized_duplicates_are_rejected_by_http_and_database()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        using var duplicateStudent = await session.Client.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(" st-100 ", "Duplicate Student", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicateStudent.StatusCode);
        Assert.Equal("conflict", (await duplicateStudent.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var duplicateEquipment = await session.Client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest(" eq-001 ", "Duplicate Equipment", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicateEquipment.StatusCode);

        await using (var context = await session.Contexts.CreateDbContextAsync())
        {
            context.Students.Add(new Student(" st-100 ", "Direct Duplicate Student"));
            var studentConstraint = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(studentConstraint.InnerException).SqlState);
        }

        await using (var context = await session.Contexts.CreateDbContextAsync())
        {
            context.Equipment.Add(new Equipment(" eq-001 ", "Direct Duplicate Equipment"));
            var equipmentConstraint = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(equipmentConstraint.InnerException).SqlState);
        }

        await using var verification = await session.Contexts.CreateDbContextAsync();
        Assert.Equal(4, await verification.Students.AsNoTracking().CountAsync());
        Assert.Equal(7, await verification.Equipment.AsNoTracking().CountAsync());
        Assert.Equal(1, await verification.Students.AsNoTracking().CountAsync(row => row.NormalizedStudentNumber == "ST-100"));
        Assert.Equal(1, await verification.Equipment.AsNoTracking().CountAsync(row => row.NormalizedIdentifier == "EQ-001"));
    }

    [PostgreSqlFact]
    [Trait("TC6", "E02")]
    public async Task TC6_E02_limit_boundary_subcases_have_exact_counts_and_item_states()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var caraId = await StudentIdAsync(session.Client, "ST-300");
        var laptopId = await EquipmentIdAsync(session.Client, "EQ-002");
        using (var single = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(caraId, laptopId, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd"))))
        {
            Assert.Equal(HttpStatusCode.Created, single.StatusCode);
        }
        await using (var verification = await session.Contexts.CreateDbContextAsync())
        {
            Assert.Equal(3, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(caraId) && row.Status == BorrowingStatus.Active));
            Assert.False((await verification.Equipment.AsNoTracking().SingleAsync(row => row.EquipmentIdentifier == "EQ-002")).IsAvailable);
        }

        await AcceptanceFixtureData.ResetAndSeedAsync(session.Contexts);
        var adaId = await StudentIdAsync(session.Client, "ST-100");
        var adaEquipment = new[]
        {
            await EquipmentIdAsync(session.Client, "EQ-002"),
            await EquipmentIdAsync(session.Client, "EQ-006")
        };
        using (var exactLimit = await session.Client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest(adaId, adaEquipment, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd"))))
        {
            Assert.Equal(HttpStatusCode.Created, exactLimit.StatusCode);
            Assert.Equal(2, (await exactLimit.Content.ReadFromJsonAsync<CheckoutResponse>())?.Borrowings.Count);
        }
        await using (var verification = await session.Contexts.CreateDbContextAsync())
        {
            Assert.Equal(3, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(adaId) && row.Status == BorrowingStatus.Active));
            Assert.All(await verification.Equipment.AsNoTracking().Where(row => new[] { "EQ-002", "EQ-006" }.Contains(row.EquipmentIdentifier)).ToListAsync(), item => Assert.False(item.IsAvailable));
        }

        await AcceptanceFixtureData.ResetAndSeedAsync(session.Contexts);
        caraId = await StudentIdAsync(session.Client, "ST-300");
        var overLimitIds = new[]
        {
            await EquipmentIdAsync(session.Client, "EQ-002"),
            await EquipmentIdAsync(session.Client, "EQ-006")
        };
        using (var overLimit = await session.Client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest(caraId, overLimitIds, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd"))))
        {
            Assert.Equal(HttpStatusCode.Conflict, overLimit.StatusCode);
            Assert.Equal("conflict", (await overLimit.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);
        }
        await using (var verification = await session.Contexts.CreateDbContextAsync())
        {
            Assert.Equal(2, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == int.Parse(caraId) && row.Status == BorrowingStatus.Active));
            var overLimitEquipmentNumbers = overLimitIds.Select(int.Parse).ToArray();
            Assert.Empty(await verification.Borrowings.AsNoTracking().Where(row => overLimitEquipmentNumbers.Contains(row.EquipmentId)).ToListAsync());
            Assert.All(await verification.Equipment.AsNoTracking().Where(row => new[] { "EQ-002", "EQ-006" }.Contains(row.EquipmentIdentifier)).ToListAsync(), item => Assert.True(item.IsAvailable));
        }
    }

    [PostgreSqlFact]
    [Trait("TC6", "E03")]
    public async Task TC6_E03_protocol_errors_have_contract_statuses_and_leave_database_unchanged()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var baseline = await CountsAsync(session);
        using var malformedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/students")
        {
            Content = new StringContent("{", Encoding.UTF8, "application/json")
        };
        using var malformed = await session.Client.SendAsync(malformedRequest);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.StartsWith("application/json", malformed.Content.Headers.ContentType?.ToString());
        Assert.Equal("invalid_json", (await malformed.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var blank = await session.Client.PostAsJsonAsync("/api/v1/students", new CreateStudentRequest("", "", null));
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal("validation_error", (await blank.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var invalidDate = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(await StudentIdAsync(session.Client, "ST-400"), await EquipmentIdAsync(session.Client, "EQ-002"), "yesterday-ish"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidDate.StatusCode);
        Assert.Equal("validation_error", (await invalidDate.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var missingResource = await session.Client.GetAsync("/api/v1/students/2147483647");
        Assert.Equal(HttpStatusCode.NotFound, missingResource.StatusCode);
        using var unknownRoute = await session.Client.GetAsync("/api/v1/not-a-route");
        Assert.Equal(HttpStatusCode.NotFound, unknownRoute.StatusCode);
        Assert.Equal("not_found", (await unknownRoute.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);
        using var unsupportedMethod = await session.Client.PutAsync("/api/v1/equipment", JsonContent.Create(new { }));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, unsupportedMethod.StatusCode);
        Assert.Equal("method_not_allowed", (await unsupportedMethod.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var businessConflict = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(await StudentIdAsync(session.Client, "ST-200"), await EquipmentIdAsync(session.Client, "EQ-002"), AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Conflict, businessConflict.StatusCode);
        Assert.Equal("conflict", (await businessConflict.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);
        Assert.Equal(baseline, await CountsAsync(session));
    }

    [PostgreSqlFact]
    [Trait("TC6", "E04")]
    public async Task TC6_E04_http_batch_failure_after_insert_rolls_back_every_row_and_equipment_change()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var before = await EquipmentAvailabilityAsync(session);
        var initialBorrowingCount = await BorrowingCountAsync(session);
        await InstallAfterInsertFaultAsync(session);
        var studentId = await StudentIdAsync(session.Client, "ST-400");
        var equipmentIds = new[]
        {
            await EquipmentIdAsync(session.Client, "EQ-002"),
            await EquipmentIdAsync(session.Client, "EQ-006")
        };
        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest(studentId, equipmentIds, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("server_error", (await response.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);
        var message = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connection string", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stack trace", message, StringComparison.OrdinalIgnoreCase);

        Assert.True(await session.Database.ExecuteScalarInt64Async("SELECT last_value FROM checkout_fault_hits;") >= 1);
        Assert.Equal(initialBorrowingCount, await BorrowingCountAsync(session));
        Assert.Equal(before, await EquipmentAvailabilityAsync(session));
        await using var verification = await session.Contexts.CreateDbContextAsync();
        var equipmentNumbers = equipmentIds.Select(int.Parse).ToArray();
        Assert.Empty(await verification.Borrowings.AsNoTracking()
            .Where(row => row.StudentId == int.Parse(studentId) && equipmentNumbers.Contains(row.EquipmentId))
            .ToListAsync());
    }

    [PostgreSqlFact]
    [Trait("TC6", "E05")]
    public async Task TC6_E05_stale_and_concurrent_checkout_requests_cannot_create_conflicting_active_rows()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var laptopId = await EquipmentIdAsync(session.Client, "EQ-002");
        var available = await session.Client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment?available=true");
        Assert.NotNull(available);
        Assert.Contains(available, row => row.Id == laptopId);

        using var first = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(await StudentIdAsync(session.Client, "ST-400"), laptopId, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var stale = await session.Client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(await StudentIdAsync(session.Client, "ST-100"), laptopId, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var equipmentNumber = int.Parse(laptopId);
        var studentNumber = int.Parse(await StudentIdAsync(session.Client, "ST-100"));
        await using (var directAttempt = await session.Contexts.CreateDbContextAsync())
        {
            directAttempt.Borrowings.Add(new Borrowing(
                studentNumber,
                equipmentNumber,
                AcceptanceFixtureData.Date(0),
                AcceptanceFixtureData.Date(2)));
            var constraint = await Assert.ThrowsAsync<DbUpdateException>(() => directAttempt.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(constraint.InnerException).SqlState);
        }

        await using (var verification = await session.Contexts.CreateDbContextAsync())
        {
            Assert.Equal(1, await verification.Borrowings.AsNoTracking()
                .CountAsync(row => row.EquipmentId == equipmentNumber && row.Status == BorrowingStatus.Active));
            Assert.True((await verification.Equipment.AsNoTracking().SingleAsync(row => row.EquipmentIdentifier == "EQ-006")).IsAvailable);
        }

        await AcceptanceFixtureData.ResetAndSeedAsync(session.Contexts);
        var resolvedEquipment = await EquipmentIdAsync(session.Client, "EQ-002");
        var firstStudentId = await StudentIdAsync(session.Client, "ST-400");
        var secondStudentId = await StudentIdAsync(session.Client, "ST-100");
        using var requestOne = new HttpRequestMessage(HttpMethod.Post, "/api/v1/borrowings")
        {
            Content = JsonContent.Create(new CreateBorrowingRequest(firstStudentId, resolvedEquipment, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")))
        };
        using var requestTwo = new HttpRequestMessage(HttpMethod.Post, "/api/v1/borrowings")
        {
            Content = JsonContent.Create(new CreateBorrowingRequest(secondStudentId, resolvedEquipment, AcceptanceFixtureData.Date(2).ToString("yyyy-MM-dd")))
        };
        var concurrent = await Task.WhenAll(session.Client.SendAsync(requestOne), session.Client.SendAsync(requestTwo));
        Assert.Single(concurrent, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(concurrent, response => response.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in concurrent)
        {
            response.Dispose();
        }
        await using var concurrentVerification = await session.Contexts.CreateDbContextAsync();
        Assert.Equal(1, await concurrentVerification.Borrowings.AsNoTracking()
            .CountAsync(row => row.EquipmentId == int.Parse(resolvedEquipment) && row.Status == BorrowingStatus.Active));
    }

    [PostgreSqlFact]
    [Trait("TC6", "E06")]
    public async Task TC6_E06_optional_and_protected_fields_have_expected_responses_and_persisted_state()
    {
        await using var session = await ApiTestSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-100");
        using var contactSet = await session.Client.PutAsJsonAsync(
            $"/api/v1/students/{studentId}",
            new UpdateStudentRequest("ST-100", "Ada Cruz", "ada@example.edu"));
        Assert.Equal(HttpStatusCode.OK, contactSet.StatusCode);
        using var contactCleared = await session.Client.PutAsJsonAsync(
            $"/api/v1/students/{studentId}",
            new UpdateStudentRequest("ST-100", "Ada Cruz", null));
        Assert.Equal(HttpStatusCode.OK, contactCleared.StatusCode);
        Assert.Null((await contactCleared.Content.ReadFromJsonAsync<StudentDto>())?.Contact);

        var cameraId = await EquipmentIdAsync(session.Client, "EQ-001");
        using var descriptionSet = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new UpdateEquipmentRequest("EQ-001", "Camera", "Loaned bag included"));
        Assert.Equal(HttpStatusCode.OK, descriptionSet.StatusCode);
        using var descriptionCleared = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new UpdateEquipmentRequest("EQ-001", "Camera", null));
        Assert.Equal(HttpStatusCode.OK, descriptionCleared.StatusCode);
        var cleared = await descriptionCleared.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.NotNull(cleared);
        Assert.Null(cleared.Description);
        Assert.False(cleared.IsAvailable);

        using var blankStudent = await session.Client.PutAsJsonAsync(
            $"/api/v1/students/{studentId}",
            new UpdateStudentRequest("ST-100", " ", null));
        Assert.Equal(HttpStatusCode.BadRequest, blankStudent.StatusCode);
        using var duplicateStudent = await session.Client.PutAsJsonAsync(
            $"/api/v1/students/{studentId}",
            new UpdateStudentRequest("ST-200", "Ada Cruz", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicateStudent.StatusCode);
        using var blankEquipment = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new UpdateEquipmentRequest("EQ-001", "", null));
        Assert.Equal(HttpStatusCode.BadRequest, blankEquipment.StatusCode);
        using var duplicateEquipment = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new UpdateEquipmentRequest("EQ-002", "Camera", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicateEquipment.StatusCode);
        using var protectedAvailability = await session.Client.PutAsJsonAsync(
            $"/api/v1/equipment/{cameraId}",
            new { equipmentCode = "EQ-001", name = "Camera", description = (string?)null, isAvailable = true });
        Assert.Equal(HttpStatusCode.BadRequest, protectedAvailability.StatusCode);

        await using var verification = await session.Contexts.CreateDbContextAsync();
        var student = await verification.Students.AsNoTracking().SingleAsync(row => row.Id == int.Parse(studentId));
        var camera = await verification.Equipment.AsNoTracking().SingleAsync(row => row.Id == int.Parse(cameraId));
        Assert.Null(student.ContactInformation);
        Assert.Equal("Ada Cruz", student.Name);
        Assert.Null(camera.Description);
        Assert.False(camera.IsAvailable);
        Assert.Equal(1, await verification.Borrowings.AsNoTracking().CountAsync(row => row.EquipmentId == camera.Id));
        Assert.Equal(2, await verification.Borrowings.AsNoTracking().CountAsync(row => row.StudentId == student.Id));
    }

    private static async Task<string> StudentIdAsync(HttpClient client, string studentNumber)
    {
        var rows = await client.GetFromJsonAsync<StudentDto[]>("/api/v1/students");
        Assert.NotNull(rows);
        return Assert.Single(rows, row => row.StudentNumber == studentNumber).Id;
    }

    private static async Task<string> EquipmentIdAsync(HttpClient client, string equipmentCode)
    {
        var rows = await client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment");
        Assert.NotNull(rows);
        return Assert.Single(rows, row => row.EquipmentCode == equipmentCode).Id;
    }

    private static async Task<(int Students, int Equipment, int Borrowings)> CountsAsync(ApiTestSession session)
    {
        await using var context = await session.Contexts.CreateDbContextAsync();
        return (
            await context.Students.AsNoTracking().CountAsync(),
            await context.Equipment.AsNoTracking().CountAsync(),
            await context.Borrowings.AsNoTracking().CountAsync());
    }

    private static async Task<int> BorrowingCountAsync(ApiTestSession session)
    {
        await using var context = await session.Contexts.CreateDbContextAsync();
        return await context.Borrowings.AsNoTracking().CountAsync();
    }

    private static async Task<Dictionary<string, bool>> EquipmentAvailabilityAsync(ApiTestSession session)
    {
        await using var context = await session.Contexts.CreateDbContextAsync();
        return await context.Equipment.AsNoTracking().OrderBy(row => row.EquipmentIdentifier)
            .ToDictionaryAsync(row => row.EquipmentIdentifier, row => row.IsAvailable);
    }

    private static async Task InstallAfterInsertFaultAsync(ApiTestSession session)
    {
        await using var context = await session.Contexts.CreateDbContextAsync();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE SEQUENCE checkout_fault_hits START WITH 1;
            CREATE FUNCTION fail_after_borrowing_insert() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NEW."EquipmentId" = (SELECT "Id" FROM "Equipment" WHERE "EquipmentIdentifier" = 'EQ-006') THEN
                    PERFORM nextval('checkout_fault_hits');
                    RAISE EXCEPTION 'Controlled failure after borrowing insert' USING ERRCODE = 'P0001';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER checkout_fault_after_insert
                AFTER INSERT ON "Borrowings"
                FOR EACH ROW EXECUTE FUNCTION fail_after_borrowing_insert();
            """);
    }
}
