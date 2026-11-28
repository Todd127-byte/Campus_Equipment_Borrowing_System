using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EquipmentBorrowing.Tests;

public sealed class ApiEndpointTests : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task OpenApi_lists_all_sixteen_operations_and_safe_server_errors()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var paths = document.RootElement.GetProperty("paths");
        var operationCount = paths.EnumerateObject().Sum(path => path.Value.EnumerateObject().Count());

        Assert.Equal(16, operationCount);
        Assert.True(paths.GetProperty("/api/v1/checkout-requests").TryGetProperty("post", out _));
        foreach (var path in paths.EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                Assert.True(operation.Value.GetProperty("responses").TryGetProperty("500", out _));
            }
        }
    }

    [Fact]
    public async Task Student_routes_validate_search_registration_updates_and_eligibility()
    {
        var searched = await _client.GetFromJsonAsync<StudentDto[]>("/api/v1/students?search=ada");
        Assert.NotNull(searched);
        Assert.Single(searched);
        Assert.Equal("ST-100", searched[0].StudentNumber);

        using var missing = await _client.GetAsync("/api/v1/students/999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        using var blank = await _client.PostAsJsonAsync("/api/v1/students", new CreateStudentRequest(" ", "", null));
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);

        using var created = await _client.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest("ST-400", "Dani Ong", null));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var student = await created.Content.ReadFromJsonAsync<StudentDto>();
        Assert.NotNull(student);
        Assert.True(student.IsEligible);

        using var updated = await _client.PutAsJsonAsync(
            $"/api/v1/students/{student.Id}",
            new UpdateStudentRequest("ST-400", "Dani Ong Updated", "dani@example.edu"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Dani Ong Updated", (await updated.Content.ReadFromJsonAsync<StudentDto>())?.FullName);

        using var duplicate = await _client.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(" st-100 ", "Duplicate Student", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        using var restricted = await _client.PatchAsJsonAsync(
            $"/api/v1/students/{student.Id}/eligibility",
            new UpdateEligibilityRequest(false));
        Assert.Equal(HttpStatusCode.OK, restricted.StatusCode);
        Assert.False((await restricted.Content.ReadFromJsonAsync<StudentDto>())?.IsEligible);

        using var sameState = await _client.PatchAsJsonAsync(
            $"/api/v1/students/{student.Id}/eligibility",
            new UpdateEligibilityRequest(false));
        Assert.Equal(HttpStatusCode.OK, sameState.StatusCode);
    }

    [Fact]
    public async Task Equipment_routes_reject_protected_availability_and_report_duplicates()
    {
        using var invalidFilter = await _client.GetAsync("/api/v1/equipment?available=maybe");
        Assert.Equal(HttpStatusCode.BadRequest, invalidFilter.StatusCode);

        var available = await _client.GetFromJsonAsync<EquipmentDto[]>("/api/v1/equipment?available=true");
        Assert.NotNull(available);
        Assert.All(available, item => Assert.True(item.IsAvailable));

        using var created = await _client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest("EQ-008", "Tripod", null));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var equipment = await created.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.NotNull(equipment);
        Assert.True(equipment.IsAvailable);

        using var duplicate = await _client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest(" eq-101 ", "Duplicate", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        using var protectedField = await _client.PutAsJsonAsync(
            $"/api/v1/equipment/{equipment.Id}",
            new { equipmentCode = "EQ-008", name = "Tripod", description = (string?)null, isAvailable = false });
        Assert.Equal(HttpStatusCode.BadRequest, protectedField.StatusCode);

        using var updated = await _client.PutAsJsonAsync(
            $"/api/v1/equipment/{equipment.Id}",
            new UpdateEquipmentRequest("EQ-008", "Camera Tripod", "Portable tripod"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var current = await updated.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.Equal("Camera Tripod", current?.Name);
        Assert.True(current?.IsAvailable);
    }

    [Fact]
    public async Task Single_checkout_return_and_history_use_server_owned_dates()
    {
        var dueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(2)).ToString("yyyy-MM-dd");
        using var created = await _client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest("1", "101", dueDate));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var borrowing = await created.Content.ReadFromJsonAsync<BorrowingDto>();
        Assert.NotNull(borrowing);
        Assert.Equal("Active", borrowing.Status);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), borrowing.BorrowedDate);

        using var returned = await _client.PostAsJsonAsync(
            $"/api/v1/borrowings/{borrowing.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        var returnedBorrowing = await returned.Content.ReadFromJsonAsync<BorrowingDto>();
        Assert.Equal("Returned", returnedBorrowing?.Status);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), returnedBorrowing?.ReturnedDate);

        using var repeated = await _client.PostAsJsonAsync(
            $"/api/v1/borrowings/{borrowing.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);

        var studentHistory = await _client.GetFromJsonAsync<BorrowingDto[]>("/api/v1/students/1/borrowings");
        Assert.NotNull(studentHistory);
        Assert.Single(studentHistory);
        var equipmentHistory = await _client.GetFromJsonAsync<BorrowingDto[]>("/api/v1/equipment/101/borrowings");
        Assert.NotNull(equipmentHistory);
        Assert.Single(equipmentHistory);

        var historySearch = await _client.GetFromJsonAsync<BorrowingDto[]>("/api/v1/borrowings?search=ADA&status=Returned");
        Assert.NotNull(historySearch);
        Assert.Single(historySearch);
        Assert.Equal(borrowing.Id, historySearch[0].Id);

        using var noMatches = await _client.GetAsync("/api/v1/borrowings?search=no-match");
        Assert.Equal("[]", await noMatches.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Multi_item_checkout_validates_references_availability_and_borrowing_limit()
    {
        var dueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(2)).ToString("yyyy-MM-dd");
        using var oneItem = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("1", ["101"], dueDate));
        Assert.Equal(HttpStatusCode.BadRequest, oneItem.StatusCode);

        using var duplicates = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("1", ["101", "101"], dueDate));
        Assert.Equal(HttpStatusCode.BadRequest, duplicates.StatusCode);

        using var missingStudent = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("999", ["101", "102"], dueDate));
        Assert.Equal(HttpStatusCode.NotFound, missingStudent.StatusCode);

        using var missingEquipment = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("1", ["101", "999"], dueDate));
        Assert.Equal(HttpStatusCode.NotFound, missingEquipment.StatusCode);

        using var ineligible = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("2", ["101", "102"], dueDate));
        Assert.Equal(HttpStatusCode.Conflict, ineligible.StatusCode);

        using var batch = await _client.PostAsJsonAsync(
            "/api/v1/checkout-requests",
            new CreateCheckoutRequest("1", ["101", "102"], dueDate));
        Assert.Equal(HttpStatusCode.Created, batch.StatusCode);
        var response = await batch.Content.ReadFromJsonAsync<CheckoutResponse>();
        Assert.NotNull(response);
        Assert.Equal(2, response.Borrowings.Count);
        Assert.All(response.Borrowings, item => Assert.Equal("Active", item.Status));

        using var unavailable = await _client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest("1", "101", dueDate));
        Assert.Equal(HttpStatusCode.Conflict, unavailable.StatusCode);

        using var third = await _client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest("1", "103", dueDate));
        Assert.Equal(HttpStatusCode.Created, third.StatusCode);

        using var overLimit = await _client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest("1", "104", dueDate));
        Assert.Equal(HttpStatusCode.Conflict, overLimit.StatusCode);
    }

    [Fact]
    public async Task Unknown_route_and_unsupported_method_return_contract_errors()
    {
        using var missing = await _client.GetAsync("/api/v1/not-a-route");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("not_found", (await missing.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);

        using var wrongMethod = await _client.PutAsync("/api/v1/equipment", JsonContent.Create(new { }));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, wrongMethod.StatusCode);
        Assert.Equal("method_not_allowed", (await wrongMethod.Content.ReadFromJsonAsync<ApiErrorDto>())?.Code);
    }

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            var students = new InMemoryStudentRepository(
            [
                new Student(1, "ST-100", "Ada Cruz", null, true),
                new Student(2, "ST-200", "Ben Diaz", null, false),
                new Student(3, "ST-300", "Cara Lim", null, true)
            ]);
            var equipment = new InMemoryEquipmentRepository();
            var borrowings = new InMemoryBorrowingRepository(students, equipment);

            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:ApplyMigrationsOnStartup"] = "false"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStudentRepository>();
                services.RemoveAll<IEquipmentRepository>();
                services.RemoveAll<IBorrowingRepository>();
                services.AddSingleton<IStudentRepository>(students);
                services.AddSingleton<IEquipmentRepository>(equipment);
                services.AddSingleton<IBorrowingRepository>(borrowings);
            });
        }
    }
}
