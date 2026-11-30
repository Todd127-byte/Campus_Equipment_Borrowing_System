using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace EquipmentBorrowing.Tests.Support;

public sealed class PostgreSqlTestDatabase : IAsyncDisposable
{
    private readonly string _databaseConnectionString;

    private PostgreSqlTestDatabase(string databaseConnectionString, string schemaName, string schemaConnectionString)
    {
        _databaseConnectionString = databaseConnectionString;
        SchemaName = schemaName;
        SchemaConnectionString = schemaConnectionString;
    }

    public string SchemaName { get; }
    public string SchemaConnectionString { get; }

    public static async Task<PostgreSqlTestDatabase> CreateAsync()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DatabasePaths.ConnectionStringEnvironmentVariable)))
        {
            throw new InvalidOperationException(
                $"Unset {DatabasePaths.ConnectionStringEnvironmentVariable} while running isolated PostgreSQL API tests. The API test host must use only the schema-scoped test connection.");
        }

        var suppliedConnectionString = Environment.GetEnvironmentVariable("EQUIPMENT_BORROWING_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(suppliedConnectionString))
        {
            throw new InvalidOperationException("Set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING to a dedicated PostgreSQL *_test database.");
        }

        var databaseBuilder = new NpgsqlConnectionStringBuilder(suppliedConnectionString);
        var databaseName = databaseBuilder.Database;
        if (string.IsNullOrWhiteSpace(databaseName) || !databaseName.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Refusing PostgreSQL integration tests unless the database name ends in _test.");
        }

        databaseBuilder.Pooling = false;
        var databaseConnectionString = databaseBuilder.ConnectionString;
        var schemaName = $"equipment_borrowing_lab6_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(databaseConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE SCHEMA \"{schemaName}\";", connection);
            await command.ExecuteNonQueryAsync();
        }

        var schemaConnectionBuilder = new NpgsqlConnectionStringBuilder(databaseConnectionString)
        {
            SearchPath = schemaName
        };
        return new PostgreSqlTestDatabase(databaseConnectionString, schemaName, schemaConnectionBuilder.ConnectionString);
    }

    public IDbContextFactory<EquipmentBorrowingDbContext> CreateFactory() =>
        new TestDbContextFactory(new DbContextOptionsBuilder<EquipmentBorrowingDbContext>()
            .UseNpgsql(SchemaConnectionString)
            .Options);

    public async Task MigrateAsync()
    {
        await using var context = await CreateFactory().CreateDbContextAsync();
        await context.Database.MigrateAsync();
    }

    public PostgreSqlApiFactory CreateApiFactory(TimeProvider clock) => new(SchemaConnectionString, clock);

    public async Task<long> ExecuteScalarInt64Async(string sql)
    {
        await using var connection = new NpgsqlConnection(SchemaConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    public async ValueTask DisposeAsync()
    {
        await using var connection = new NpgsqlConnection(_databaseConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{SchemaName}\" CASCADE;", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class TestDbContextFactory(DbContextOptions<EquipmentBorrowingDbContext> options)
        : IDbContextFactory<EquipmentBorrowingDbContext>
    {
        public EquipmentBorrowingDbContext CreateDbContext() => new(options);

        public Task<EquipmentBorrowingDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CreateDbContext());
        }
    }
}

public sealed class PostgreSqlApiFactory(string schemaConnectionString, TimeProvider clock)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EquipmentBorrowing"] = schemaConnectionString,
                ["Database:ApplyMigrationsOnStartup"] = "false",
                ["Database:SeedSampleData"] = "false"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(clock);
        });
    }
}
