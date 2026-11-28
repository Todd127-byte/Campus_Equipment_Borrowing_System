using EquipmentBorrowing.Api.Infrastructure;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using System.Globalization;

namespace EquipmentBorrowing.Api.Endpoints;

public static class EquipmentEndpoints
{
    public static RouteGroupBuilder MapEquipmentEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/equipment", GetEquipmentAsync)
            .WithName("GetEquipment")
            .Produces<IReadOnlyList<EquipmentDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .DocumentServerError();
        api.MapGet("/equipment/{id}", GetEquipmentByIdAsync)
            .WithName("GetEquipmentById")
            .Produces<EquipmentDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .DocumentServerError();
        api.MapPost("/equipment", CreateEquipmentAsync)
            .WithName("CreateEquipment")
            .Accepts<CreateEquipmentRequest>("application/json")
            .Produces<EquipmentDto>(StatusCodes.Status201Created)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();
        api.MapPut("/equipment/{id}", UpdateEquipmentAsync)
            .WithName("UpdateEquipment")
            .Accepts<UpdateEquipmentRequest>("application/json")
            .Produces<EquipmentDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .DocumentServerError();

        return api;
    }

    private static async Task<IResult> GetEquipmentAsync(
        HttpContext context,
        ManageEquipmentService equipment,
        CancellationToken cancellationToken)
    {
        ApiRequest.ValidateQueryKeys(context.Request.Query, "available");
        bool? available = null;
        if (context.Request.Query.TryGetValue("available", out var rawAvailable))
        {
            if (!bool.TryParse(rawAvailable.ToString(), out var parsedAvailable))
            {
                throw new ApiRequestException(400, "invalid_query", "The available query value must be true or false.");
            }

            available = parsedAvailable;
        }

        var rows = available == true
            ? await equipment.GetAvailableAsync(cancellationToken)
            : await equipment.GetAllAsync(cancellationToken);
        var result = available == false
            ? rows.Where(item => !item.IsAvailable)
            : rows;
        return Results.Ok(result.Select(ToDto).ToArray());
    }

    private static async Task<IResult> GetEquipmentByIdAsync(
        string id,
        IEquipmentRepository equipment,
        CancellationToken cancellationToken)
    {
        if (!ApiRequest.TryParseDatabaseId(id, out var equipmentId))
        {
            throw new ApiRequestException(400, "invalid_id", "Equipment ID must be an ID previously returned by the API.");
        }

        var row = await equipment.GetByIdAsync(equipmentId, cancellationToken)
                  ?? throw new ResourceNotFoundException("Equipment was not found.");
        return Results.Ok(ToDto(row));
    }

    private static async Task<IResult> CreateEquipmentAsync(
        HttpContext context,
        ManageEquipmentService equipment,
        CancellationToken cancellationToken)
    {
        var request = await ApiRequest.ReadJsonAsync<CreateEquipmentRequest>(context.Request, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.EquipmentCode) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new RequestValidationException("Equipment code and name are required.");
        }

        var id = await equipment.RegisterAsync(
            request.EquipmentCode,
            request.Name,
            request.Description,
            cancellationToken);
        var dto = new EquipmentDto(
            ApiRequest.DatabaseId(id),
            request.EquipmentCode.Trim(),
            request.Name.Trim(),
            NormalizeOptional(request.Description),
            IsAvailable: true);
        return Results.Created($"/api/v1/equipment/{dto.Id}", dto);
    }

    private static async Task<IResult> UpdateEquipmentAsync(
        string id,
        HttpContext context,
        ManageEquipmentService equipment,
        IEquipmentRepository equipmentRepository,
        CancellationToken cancellationToken)
    {
        if (!ApiRequest.TryParseDatabaseId(id, out var equipmentId))
        {
            throw new ApiRequestException(400, "invalid_id", "Equipment ID must be an ID previously returned by the API.");
        }

        var request = await ApiRequest.ReadJsonAsync<UpdateEquipmentRequest>(context.Request, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.EquipmentCode) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new RequestValidationException("Equipment code and name are required.");
        }

        await equipment.UpdateAsync(equipmentId, request.EquipmentCode, request.Name, request.Description, cancellationToken);
        var updated = await equipmentRepository.GetByIdAsync(equipmentId, cancellationToken)
                      ?? throw new ResourceNotFoundException("Equipment was not found.");
        return Results.Ok(ToDto(updated));
    }

    private static EquipmentDto ToDto(Equipment item) => new(
        ApiRequest.DatabaseId(item.Id),
        item.EquipmentIdentifier,
        item.Name,
        item.Description,
        item.IsAvailable);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
