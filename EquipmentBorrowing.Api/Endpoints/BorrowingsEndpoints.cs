using EquipmentBorrowing.Api.Infrastructure;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Models;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using System.Globalization;

namespace EquipmentBorrowing.Api.Endpoints;

public static class BorrowingsEndpoints
{
    public static RouteGroupBuilder MapBorrowingsEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/borrowings", CreateBorrowingAsync)
            .WithName("CreateBorrowing")
            .Accepts<CreateBorrowingRequest>("application/json")
            .Produces<BorrowingDto>(StatusCodes.Status201Created)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapPost("/checkout-requests", CreateCheckoutAsync)
            .WithName("CreateCheckoutRequest")
            .Accepts<CreateCheckoutRequest>("application/json")
            .Produces<CheckoutResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapPost("/borrowings/{id}/return", ReturnBorrowingAsync)
            .WithName("ReturnBorrowing")
            .Accepts<ReturnBorrowingRequest>("application/json")
            .Produces<BorrowingDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapGet("/borrowings/{id}", GetBorrowingAsync)
            .WithName("GetBorrowing")
            .Produces<BorrowingDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();
        api.MapGet("/borrowings", SearchBorrowingsAsync)
            .WithName("SearchBorrowings")
            .Produces<IReadOnlyList<BorrowingDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .DocumentServerError();
        api.MapGet("/students/{id}/borrowings", GetStudentHistoryAsync)
            .WithName("GetStudentBorrowings")
            .Produces<IReadOnlyList<BorrowingDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();
        api.MapGet("/equipment/{id}/borrowings", GetEquipmentHistoryAsync)
            .WithName("GetEquipmentBorrowings")
            .Produces<IReadOnlyList<BorrowingDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();

        return api;
    }

    private static async Task<IResult> CreateBorrowingAsync(
        HttpContext context,
        BorrowEquipmentService checkout,
        IStudentRepository students,
        IEquipmentRepository equipment,
        IBorrowingRepository borrowings,
        CancellationToken cancellationToken)
    {
        var request = await ApiRequest.ReadJsonAsync<CreateBorrowingRequest>(context.Request, cancellationToken);
        var studentId = ParseRequiredId(request.StudentId, "studentId");
        var equipmentId = ParseRequiredId(request.EquipmentId, "equipmentId");
        var expectedReturnDate = ParseRequiredDate(request.ExpectedReturnDate);

        await RequireStudentAsync(students, studentId, cancellationToken);
        await RequireEquipmentAsync(equipment, equipmentId, cancellationToken);

        var borrowingId = await checkout.BorrowEquipmentAsync(
            studentId,
            equipmentId,
            expectedReturnDate.ToDateTime(TimeOnly.MinValue),
            cancellationToken);
        var borrowing = await LoadBorrowingAsync(borrowings, students, equipment, borrowingId, cancellationToken);
        return Results.Created($"/api/v1/borrowings/{borrowing.Id}", borrowing);
    }

    private static async Task<IResult> CreateCheckoutAsync(
        HttpContext context,
        BorrowEquipmentService checkout,
        IStudentRepository students,
        IEquipmentRepository equipment,
        IBorrowingRepository borrowings,
        CancellationToken cancellationToken)
    {
        var request = await ApiRequest.ReadJsonAsync<CreateCheckoutRequest>(context.Request, cancellationToken);
        var studentId = ParseRequiredId(request.StudentId, "studentId");
        var expectedReturnDate = ParseRequiredDate(request.ExpectedReturnDate);

        if (request.EquipmentIds is null || request.EquipmentIds.Count < 2)
        {
            throw new RequestValidationException("A checkout request must contain at least two equipment IDs.");
        }

        var equipmentIds = request.EquipmentIds
            .Select(id => ParseRequiredId(id, "equipmentIds"))
            .ToArray();
        if (equipmentIds.Distinct().Count() != equipmentIds.Length)
        {
            throw new RequestValidationException("A checkout request cannot repeat an equipment ID.");
        }

        await RequireStudentAsync(students, studentId, cancellationToken);
        foreach (var equipmentId in equipmentIds)
        {
            await RequireEquipmentAsync(equipment, equipmentId, cancellationToken);
        }

        var createdIds = await checkout.BorrowMultipleEquipmentAsync(
            studentId,
            equipmentIds,
            expectedReturnDate.ToDateTime(TimeOnly.MinValue),
            cancellationToken);
        var created = new List<BorrowingDto>(createdIds.Count);
        foreach (var id in createdIds)
        {
            created.Add(await LoadBorrowingAsync(borrowings, students, equipment, id, cancellationToken));
        }

        return Results.Json(new CheckoutResponse(created), statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> ReturnBorrowingAsync(
        string id,
        HttpContext context,
        ReturnEquipmentService returns,
        IBorrowingRepository borrowings,
        IStudentRepository students,
        IEquipmentRepository equipment,
        CancellationToken cancellationToken)
    {
        var borrowingId = ParseBorrowingId(id);
        _ = await ApiRequest.ReadJsonAsync<ReturnBorrowingRequest>(context.Request, cancellationToken);
        await returns.ReturnEquipmentAsync(borrowingId, cancellationToken);
        var updated = await LoadBorrowingAsync(borrowings, students, equipment, borrowingId, cancellationToken);
        return Results.Ok(updated);
    }

    private static async Task<IResult> GetBorrowingAsync(
        string id,
        IBorrowingRepository borrowings,
        IStudentRepository students,
        IEquipmentRepository equipment,
        CancellationToken cancellationToken)
    {
        var borrowingId = ParseBorrowingId(id);
        return Results.Ok(await LoadBorrowingAsync(borrowings, students, equipment, borrowingId, cancellationToken));
    }

    private static async Task<IResult> SearchBorrowingsAsync(
        HttpContext context,
        BrowseBorrowingsService borrowings,
        CancellationToken cancellationToken)
    {
        var query = context.Request.Query;
        ApiRequest.ValidateQueryKeys(query, "search", "status", "sort", "direction");
        var status = ParseEnumQuery(query, "status", "All", ["All", "Active", "Returned"]);
        var sort = ParseEnumQuery(query, "sort", "borrowedDate", ["borrowedDate", "expectedReturnDate"]);
        var direction = ParseEnumQuery(query, "direction", "asc", ["asc", "desc"]);
        var criteria = new BorrowingSearchCriteria(
            SearchText: NullIfEmpty(query["search"].ToString().Trim()),
            Status: status switch
            {
                "Active" => BorrowingStatusFilter.Active,
                "Returned" => BorrowingStatusFilter.Returned,
                _ => BorrowingStatusFilter.All
            },
            SortField: sort == "expectedReturnDate"
                ? BorrowingSortField.ExpectedReturnDate
                : BorrowingSortField.CheckoutDate,
            Descending: direction == "desc");

        var rows = await borrowings.SearchAsync(criteria, cancellationToken);
        return Results.Ok(rows.Select(ToDto).ToArray());
    }

    private static async Task<IResult> GetStudentHistoryAsync(
        string id,
        IStudentRepository students,
        BrowseBorrowingsService borrowings,
        CancellationToken cancellationToken)
    {
        var studentId = ParseRouteDatabaseId(id, "Student");
        await RequireStudentAsync(students, studentId, cancellationToken);
        var rows = await borrowings.GetStudentHistoryAsync(studentId, cancellationToken);
        return Results.Ok(rows.Select(ToDto).ToArray());
    }

    private static async Task<IResult> GetEquipmentHistoryAsync(
        string id,
        IEquipmentRepository equipment,
        BrowseBorrowingsService borrowings,
        CancellationToken cancellationToken)
    {
        var equipmentId = ParseRouteDatabaseId(id, "Equipment");
        await RequireEquipmentAsync(equipment, equipmentId, cancellationToken);
        var rows = await borrowings.GetEquipmentHistoryAsync(equipmentId, cancellationToken);
        return Results.Ok(rows.Select(ToDto).ToArray());
    }

    private static async Task<BorrowingDto> LoadBorrowingAsync(
        IBorrowingRepository borrowings,
        IStudentRepository students,
        IEquipmentRepository equipment,
        Guid id,
        CancellationToken cancellationToken)
    {
        var borrowing = await borrowings.GetByIdAsync(id, cancellationToken)
                        ?? throw new ResourceNotFoundException("Borrowing record was not found.");
        var student = await RequireStudentAsync(students, borrowing.StudentId, cancellationToken);
        var item = await RequireEquipmentAsync(equipment, borrowing.EquipmentId, cancellationToken);

        return new BorrowingDto(
            borrowing.Id.ToString("D", CultureInfo.InvariantCulture),
            ApiRequest.DatabaseId(student.Id),
            ApiRequest.DatabaseId(item.Id),
            DateOnly.FromDateTime(borrowing.DateBorrowed),
            DateOnly.FromDateTime(borrowing.ExpectedReturnDate),
            borrowing.ActualReturnDate.HasValue ? DateOnly.FromDateTime(borrowing.ActualReturnDate.Value) : null,
            borrowing.Status.ToString(),
            student.InstitutionalStudentNumber,
            student.Name,
            item.EquipmentIdentifier,
            item.Name);
    }

    private static BorrowingDto ToDto(BorrowingRecordSummary row) => new(
        row.BorrowingId.ToString("D", CultureInfo.InvariantCulture),
        ApiRequest.DatabaseId(row.StudentId),
        ApiRequest.DatabaseId(row.EquipmentId),
        DateOnly.FromDateTime(row.DateBorrowed),
        DateOnly.FromDateTime(row.ExpectedReturnDate),
        row.ActualReturnDate.HasValue ? DateOnly.FromDateTime(row.ActualReturnDate.Value) : null,
        row.Status.ToString(),
        row.StudentNumber,
        row.StudentName,
        row.EquipmentIdentifier,
        row.EquipmentName);

    private static async Task<EquipmentBorrowing.Domain.Student> RequireStudentAsync(
        IStudentRepository students,
        int id,
        CancellationToken cancellationToken) =>
        await students.GetByIdAsync(id, cancellationToken)
        ?? throw new ResourceNotFoundException("Student was not found.");

    private static async Task<EquipmentBorrowing.Domain.Equipment> RequireEquipmentAsync(
        IEquipmentRepository equipment,
        int id,
        CancellationToken cancellationToken) =>
        await equipment.GetByIdAsync(id, cancellationToken)
        ?? throw new ResourceNotFoundException("Equipment was not found.");

    private static int ParseRequiredId(string? value, string fieldName)
    {
        if (!ApiRequest.TryParseDatabaseId(value, out var id))
        {
            throw new RequestValidationException($"{fieldName} must be a string ID previously returned by the API.");
        }

        return id;
    }

    private static int ParseRouteDatabaseId(string? value, string resourceName)
    {
        if (!ApiRequest.TryParseDatabaseId(value, out var id))
        {
            throw new ApiRequestException(400, "invalid_id", $"{resourceName} ID must be an ID previously returned by the API.");
        }

        return id;
    }

    private static Guid ParseBorrowingId(string value)
    {
        if (!Guid.TryParse(value, out var id))
        {
            throw new ApiRequestException(400, "invalid_id", "Borrowing ID must be an ID previously returned by the API.");
        }

        return id;
    }

    private static DateOnly ParseRequiredDate(string? value)
    {
        if (!ApiRequest.TryParseLocalDate(value, out var date))
        {
            throw new RequestValidationException("expectedReturnDate must use the YYYY-MM-DD format.");
        }

        return date;
    }

    private static string ParseEnumQuery(
        IQueryCollection query,
        string key,
        string defaultValue,
        IReadOnlyList<string> supported)
    {
        if (!query.TryGetValue(key, out var raw))
        {
            return defaultValue;
        }

        var value = raw.ToString().Trim();
        var match = supported.FirstOrDefault(item => string.Equals(item, value, StringComparison.OrdinalIgnoreCase));
        return match ?? throw new ApiRequestException(
            400,
            "invalid_query",
            $"Unsupported {key} value. Supported values are {string.Join(", ", supported)}.");
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;
}
