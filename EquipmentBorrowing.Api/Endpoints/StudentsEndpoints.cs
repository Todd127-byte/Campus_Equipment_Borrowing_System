using EquipmentBorrowing.Api.Infrastructure;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using System.Globalization;

namespace EquipmentBorrowing.Api.Endpoints;

public static class StudentsEndpoints
{
    public static RouteGroupBuilder MapStudentsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/students", GetStudentsAsync)
            .WithName("GetStudents")
            .Produces<IReadOnlyList<StudentDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .DocumentServerError();
        api.MapGet("/students/{id}", GetStudentAsync)
            .WithName("GetStudent")
            .Produces<StudentDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();
        api.MapPost("/students", CreateStudentAsync)
            .WithName("CreateStudent")
            .Accepts<CreateStudentRequest>("application/json")
            .Produces<StudentDto>(StatusCodes.Status201Created)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapPut("/students/{id}", UpdateStudentAsync)
            .WithName("UpdateStudent")
            .Accepts<UpdateStudentRequest>("application/json")
            .Produces<StudentDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapPatch("/students/{id}/eligibility", UpdateEligibilityAsync)
            .WithName("UpdateStudentEligibility")
            .Accepts<UpdateEligibilityRequest>("application/json")
            .Produces<StudentDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();

        return api;
    }

    private static async Task<IResult> GetStudentsAsync(
        HttpContext context,
        ManageStudentsService students,
        CancellationToken cancellationToken)
    {
        ApiRequest.ValidateQueryKeys(context.Request.Query, "search");
        var rows = await students.GetAllAsync(cancellationToken);
        var search = context.Request.Query["search"].ToString().Trim();
        var matches = string.IsNullOrEmpty(search)
            ? rows
            : rows.Where(student => student.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                    student.InstitutionalStudentNumber.Contains(search, StringComparison.OrdinalIgnoreCase));

        return Results.Ok(matches.Select(ToDto).ToArray());
    }

    private static async Task<IResult> GetStudentAsync(
        string id,
        IStudentRepository students,
        CancellationToken cancellationToken)
    {
        if (!ApiRequest.TryParseDatabaseId(id, out var studentId))
        {
            throw new ApiRequestException(400, "invalid_id", "Student ID must be an ID previously returned by the API.");
        }

        var student = await students.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new ResourceNotFoundException("Student was not found.");
        return Results.Ok(ToDto(student));
    }

    private static async Task<IResult> CreateStudentAsync(
        HttpContext context,
        ManageStudentsService students,
        CancellationToken cancellationToken)
    {
        var request = await ApiRequest.ReadJsonAsync<CreateStudentRequest>(context.Request, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.StudentNumber) || string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new RequestValidationException("Student number and full name are required.");
        }

        var id = await students.RegisterAsync(
            request.StudentNumber,
            request.FullName,
            request.Contact,
            cancellationToken);

        var dto = new StudentDto(
            ApiRequest.DatabaseId(id),
            request.StudentNumber.Trim(),
            request.FullName.Trim(),
            NormalizeOptional(request.Contact),
            IsEligible: true);
        return Results.Created($"/api/v1/students/{dto.Id}", dto);
    }

    private static async Task<IResult> UpdateStudentAsync(
        string id,
        HttpContext context,
        ManageStudentsService students,
        IStudentRepository studentRepository,
        CancellationToken cancellationToken)
    {
        if (!ApiRequest.TryParseDatabaseId(id, out var studentId))
        {
            throw new ApiRequestException(400, "invalid_id", "Student ID must be an ID previously returned by the API.");
        }

        var request = await ApiRequest.ReadJsonAsync<UpdateStudentRequest>(context.Request, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.StudentNumber) || string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new RequestValidationException("Student number and full name are required.");
        }

        await students.UpdateAsync(studentId, request.StudentNumber, request.FullName, request.Contact, cancellationToken);
        var updated = await studentRepository.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new ResourceNotFoundException("Student was not found.");
        return Results.Ok(ToDto(updated));
    }

    private static async Task<IResult> UpdateEligibilityAsync(
        string id,
        HttpContext context,
        ManageStudentsService students,
        IStudentRepository studentRepository,
        CancellationToken cancellationToken)
    {
        if (!ApiRequest.TryParseDatabaseId(id, out var studentId))
        {
            throw new ApiRequestException(400, "invalid_id", "Student ID must be an ID previously returned by the API.");
        }

        var request = await ApiRequest.ReadJsonAsync<UpdateEligibilityRequest>(context.Request, cancellationToken);
        if (!request.IsEligible.HasValue)
        {
            throw new RequestValidationException("isEligible must be a Boolean value.");
        }

        await students.SetEligibilityAsync(studentId, request.IsEligible.Value, cancellationToken);
        var updated = await studentRepository.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new ResourceNotFoundException("Student was not found.");
        return Results.Ok(ToDto(updated));
    }

    private static StudentDto ToDto(Student student) => new(
        ApiRequest.DatabaseId(student.Id),
        student.InstitutionalStudentNumber,
        student.Name,
        student.ContactInformation,
        student.IsAllowedToBorrow);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
