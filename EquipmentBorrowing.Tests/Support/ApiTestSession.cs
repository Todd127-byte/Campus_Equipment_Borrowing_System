using System.Net.Http;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Tests.Support;

internal sealed class ApiTestSession : IAsyncDisposable
{
    private readonly PostgreSqlApiFactory _apiFactory;

    private ApiTestSession(
        PostgreSqlTestDatabase database,
        IDbContextFactory<EquipmentBorrowingDbContext> contexts,
        PostgreSqlApiFactory apiFactory,
        HttpClient client)
    {
        Database = database;
        Contexts = contexts;
        _apiFactory = apiFactory;
        Client = client;
    }

    public PostgreSqlTestDatabase Database { get; }
    public IDbContextFactory<EquipmentBorrowingDbContext> Contexts { get; }
    public HttpClient Client { get; }

    public static async Task<ApiTestSession> CreateSeededAsync()
    {
        var database = await PostgreSqlTestDatabase.CreateAsync();
        try
        {
            await database.MigrateAsync();
            var contexts = database.CreateFactory();
            await AcceptanceFixtureData.ResetAndSeedAsync(contexts);
            var apiFactory = database.CreateApiFactory(new FixedReferenceClock());
            var client = apiFactory.CreateClient();
            return new ApiTestSession(database, contexts, apiFactory, client);
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _apiFactory.DisposeAsync();
        await Database.DisposeAsync();
    }
}
