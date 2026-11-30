using EquipmentBorrowing.Api.Endpoints;
using EquipmentBorrowing.Api.Middleware;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Infrastructure.Persistence;
using EquipmentBorrowing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi("v1");
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});
builder.Services.AddDbContextFactory<EquipmentBorrowingDbContext>(options =>
    options.UseNpgsql(DatabasePaths.GetConnectionString(builder.Configuration)));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<IStudentRepository, EfStudentRepository>();
builder.Services.AddScoped<IEquipmentRepository, EfEquipmentRepository>();
builder.Services.AddScoped<IBorrowingRepository, EfBorrowingRepository>();
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddScoped<ManageStudentsService>();
builder.Services.AddScoped<ManageEquipmentService>();
builder.Services.AddScoped<BorrowEquipmentService>();
builder.Services.AddScoped<ReturnEquipmentService>();
builder.Services.AddScoped<BrowseBorrowingsService>();
builder.Services.AddScoped<GetActiveBorrowingsService>();

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseMiddleware<ApiStatusCodeMiddleware>();
app.MapOpenApi();

var api = app.MapGroup("/api/v1");
api.MapStudentsEndpoints();
api.MapEquipmentEndpoints();
api.MapBorrowingsEndpoints();

if (builder.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(
        seedIfEmpty: builder.Configuration.GetValue("Database:SeedSampleData", false));
}

await app.RunAsync();

public partial class Program;
