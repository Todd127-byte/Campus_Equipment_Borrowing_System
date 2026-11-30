using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using EquipmentBorrowing.Application.Exceptions;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Desktop.Services;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using EquipmentBorrowing.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentBorrowing.Tests;

public sealed class Lab6TransportAndPersistenceTests
{
    [Fact]
    [Trait("TC6", "E07a")]
    public async Task TC6_E07a_client_reports_no_response_without_retrying()
    {
        var handler = new NoResponseHandler();
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://127.0.0.1:59999/") };
        var api = new EquipmentBorrowingApiClient(httpClient);

        await Assert.ThrowsAsync<ApiConnectionException>(() => api.GetStudentsAsync());
        Assert.Equal(1, handler.RequestCount);

        await Assert.ThrowsAsync<ApiOutcomeUnknownException>(() => api.CreateStudentAsync(
            new CreateStudentRequest("ST-NORESPONSE", "No Response", null)));
        Assert.Equal(2, handler.RequestCount);
    }

    [PostgreSqlFact]
    [Trait("TC6", "E07b")]
    public async Task TC6_E07b_reachable_api_server_error_is_safe_and_has_no_partial_write()
    {
        await using var session = await Lab6ApiSession.CreateSeededAsync();
        var before = await BorrowingCountAsync(session.Contexts);
        await InstallAfterInsertFaultAsync(session);
        var api = new EquipmentBorrowingApiClient(session.Client);
        var studentId = await StudentIdAsync(session.Client, "ST-400");
        var equipmentIds = new[]
        {
            await EquipmentIdAsync(session.Client, "EQ-002"),
            await EquipmentIdAsync(session.Client, "EQ-006")
        };

        var exception = await Assert.ThrowsAsync<ApiResponseException>(() => api.CreateCheckoutAsync(
            new CreateCheckoutRequest(
                studentId,
                equipmentIds,
                Lab6FixtureData.Date(2).ToString("yyyy-MM-dd"))));

        Assert.Equal(500, exception.StatusCode);
        Assert.Equal("server_error", exception.Code);
        await using var fresh = await session.Contexts.CreateDbContextAsync();
        Assert.Equal(before, await fresh.Borrowings.AsNoTracking().CountAsync());
        Assert.True((await fresh.Equipment.AsNoTracking().SingleAsync(item => item.EquipmentIdentifier == "EQ-006")).IsAvailable);
        Assert.True(await session.Database.ExecuteScalarInt64Async("SELECT last_value FROM lab6_checkout_fault_hits;") >= 1);
    }

    [PostgreSqlFact]
    [Trait("TC6", "E07c")]
    public async Task TC6_E07c_committed_write_with_dropped_response_is_unknown_without_retry()
    {
        await using var session = await Lab6ApiSession.CreateSeededAsync();
        var studentId = await StudentIdAsync(session.Client, "ST-400");
        var equipmentId = await EquipmentIdAsync(session.Client, "EQ-006");
        var dropResponse = new DropSuccessfulMutationResponseHandler(session.Client);
        using var droppingClient = new HttpClient(dropResponse)
        {
            BaseAddress = new Uri("http://lab6.test/")
        };
        var api = new EquipmentBorrowingApiClient(droppingClient);

        var exception = await Assert.ThrowsAsync<ApiOutcomeUnknownException>(() => api.CreateBorrowingAsync(
            new CreateBorrowingRequest(studentId, equipmentId, Lab6FixtureData.Date(2).ToString("yyyy-MM-dd"))));
        Assert.Contains("refresh", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, dropResponse.RequestCount);

        await using var fresh = await session.Contexts.CreateDbContextAsync();
        var active = await fresh.Borrowings.AsNoTracking()
            .SingleAsync(row => row.EquipmentId == int.Parse(equipmentId) && row.Status == BorrowingStatus.Active);
        Assert.Equal(int.Parse(studentId), active.StudentId);
        Assert.False((await fresh.Equipment.AsNoTracking()
            .SingleAsync(row => row.Id == int.Parse(equipmentId))).IsAvailable);
    }

    [PostgreSqlFact]
    [Trait("TC6", "E08")]
    public async Task TC6_E08_data_survives_api_process_restart()
    {
        await using var database = await PostgreSqlTestDatabase.CreateAsync();
        await database.MigrateAsync();
        var contexts = database.CreateFactory();
        await Lab6FixtureData.ResetAndSeedAsync(contexts);
        await using var harness = new ApiProcessHarness(database.SchemaConnectionString);
        await harness.StartAsync();

        using var client = new HttpClient { BaseAddress = harness.BaseAddress };
        using var createdStudentResponse = await client.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest("ST-E08", "Restart Student", "restart@example.edu"));
        Assert.Equal(HttpStatusCode.Created, createdStudentResponse.StatusCode);
        var createdStudent = await createdStudentResponse.Content.ReadFromJsonAsync<StudentDto>();
        Assert.NotNull(createdStudent);
        using var createdEquipmentResponse = await client.PostAsJsonAsync(
            "/api/v1/equipment",
            new CreateEquipmentRequest("EQ-E08", "Restart Equipment", "E08 persistence"));
        Assert.Equal(HttpStatusCode.Created, createdEquipmentResponse.StatusCode);
        var createdEquipment = await createdEquipmentResponse.Content.ReadFromJsonAsync<EquipmentDto>();
        Assert.NotNull(createdEquipment);

        using var borrowedResponse = await client.PostAsJsonAsync(
            "/api/v1/borrowings",
            new CreateBorrowingRequest(createdStudent.Id, createdEquipment.Id, DateOnly.FromDateTime(DateTime.Today).AddDays(2).ToString("yyyy-MM-dd")));
        Assert.Equal(HttpStatusCode.Created, borrowedResponse.StatusCode);
        var borrowing = await borrowedResponse.Content.ReadFromJsonAsync<BorrowingDto>();
        Assert.NotNull(borrowing);
        using var returnedResponse = await client.PostAsJsonAsync(
            $"/api/v1/borrowings/{borrowing.Id}/return",
            new ReturnBorrowingRequest());
        Assert.Equal(HttpStatusCode.OK, returnedResponse.StatusCode);
        Assert.Equal("Returned", (await returnedResponse.Content.ReadFromJsonAsync<BorrowingDto>())?.Status);
        await harness.StopAsync();

        await using (var afterStop = await contexts.CreateDbContextAsync())
        {
            Assert.Equal("ST-E08", (await afterStop.Students.AsNoTracking().SingleAsync(row => row.Id == int.Parse(createdStudent.Id))).InstitutionalStudentNumber);
            Assert.Equal("EQ-E08", (await afterStop.Equipment.AsNoTracking().SingleAsync(row => row.Id == int.Parse(createdEquipment.Id))).EquipmentIdentifier);
            Assert.Equal(BorrowingStatus.Returned, (await afterStop.Borrowings.AsNoTracking().SingleAsync(row => row.Id == Guid.Parse(borrowing.Id))).Status);
        }

        await harness.StartAsync();
        using var restartedClient = new HttpClient { BaseAddress = harness.BaseAddress };
        var persistedStudent = await restartedClient.GetFromJsonAsync<StudentDto>($"/api/v1/students/{createdStudent.Id}");
        var persistedEquipment = await restartedClient.GetFromJsonAsync<EquipmentDto>($"/api/v1/equipment/{createdEquipment.Id}");
        var persistedBorrowing = await restartedClient.GetFromJsonAsync<BorrowingDto>($"/api/v1/borrowings/{borrowing.Id}");
        Assert.Equal("ST-E08", persistedStudent?.StudentNumber);
        Assert.Equal("EQ-E08", persistedEquipment?.EquipmentCode);
        Assert.True(persistedEquipment?.IsAvailable);
        Assert.Equal("Returned", persistedBorrowing?.Status);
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

    private static async Task<int> BorrowingCountAsync(IDbContextFactory<EquipmentBorrowingDbContext> contexts)
    {
        await using var context = await contexts.CreateDbContextAsync();
        return await context.Borrowings.AsNoTracking().CountAsync();
    }

    private static async Task InstallAfterInsertFaultAsync(Lab6ApiSession session)
    {
        await using var context = await session.Contexts.CreateDbContextAsync();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE SEQUENCE lab6_checkout_fault_hits START WITH 1;
            CREATE FUNCTION lab6_fail_after_borrowing_insert() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NEW."EquipmentId" = (SELECT "Id" FROM "Equipment" WHERE "EquipmentIdentifier" = 'EQ-006') THEN
                    PERFORM nextval('lab6_checkout_fault_hits');
                    RAISE EXCEPTION 'Lab 6 controlled failure after borrowing insert' USING ERRCODE = 'P0001';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER lab6_checkout_fault_after_insert
                AFTER INSERT ON "Borrowings"
                FOR EACH ROW EXECUTE FUNCTION lab6_fail_after_borrowing_insert();
            """);
    }

    private sealed class NoResponseHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            throw new HttpRequestException("The test transport deliberately returned no HTTP response.");
        }
    }

    private sealed class DropSuccessfulMutationResponseHandler(HttpClient server) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            using var clone = await CloneRequestAsync(request, cancellationToken);
            var response = await server.SendAsync(clone, cancellationToken);
            if (request.Method != HttpMethod.Get && response.IsSuccessStatusCode)
            {
                response.Dispose();
                throw new HttpRequestException("The test transport dropped the successful response after the server committed.");
            }

            return response;
        }

        private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri)
            {
                Version = request.Version,
                VersionPolicy = request.VersionPolicy
            };
            foreach (var header in request.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            if (request.Content is not null)
            {
                var body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
                clone.Content = new ByteArrayContent(body);
                foreach (var header in request.Content.Headers)
                {
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            return clone;
        }
    }

    private sealed class ApiProcessHarness(string connectionString) : IAsyncDisposable
    {
        private readonly int _port = ReservePort();
        private Process? _process;

        public Uri BaseAddress => new($"http://127.0.0.1:{_port}/");

        public async Task StartAsync()
        {
            if (_process is { HasExited: false })
            {
                return;
            }

            var apiAssembly = Path.Combine(AppContext.BaseDirectory, "EquipmentBorrowing.Api.dll");
            if (!File.Exists(apiAssembly))
            {
                throw new FileNotFoundException("The API assembly was not copied to the test output directory.", apiAssembly);
            }

            var startInfo = new ProcessStartInfo("dotnet", $"\"{apiAssembly}\"")
            {
                WorkingDirectory = AppContext.BaseDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.Environment["ASPNETCORE_URLS"] = BaseAddress.ToString().TrimEnd('/');
            startInfo.Environment["ConnectionStrings__EquipmentBorrowing"] = connectionString;
            startInfo.Environment["Database__ApplyMigrationsOnStartup"] = "false";
            startInfo.Environment["Database__SeedSampleData"] = "false";
            startInfo.Environment.Remove("EQUIPMENT_BORROWING_CONNECTION_STRING");
            _process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start the API process.");
            _ = _process.StandardOutput.ReadToEndAsync();
            _ = _process.StandardError.ReadToEndAsync();

            using var probe = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTimeOffset.UtcNow.AddSeconds(20);
            while (DateTimeOffset.UtcNow < deadline)
            {
                if (_process.HasExited)
                {
                    throw new InvalidOperationException($"The API process exited during startup with code {_process.ExitCode}.");
                }

                try
                {
                    using var response = await probe.GetAsync("api/v1/equipment");
                    if (response.IsSuccessStatusCode)
                    {
                        return;
                    }
                }
                catch (HttpRequestException)
                {
                }
                catch (TaskCanceledException)
                {
                }

                await Task.Delay(100);
            }

            throw new TimeoutException("The API process did not become ready within 20 seconds.");
        }

        public async Task StopAsync()
        {
            if (_process is null)
            {
                return;
            }

            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync();
            }

            _process.Dispose();
            _process = null;
        }

        public async ValueTask DisposeAsync() => await StopAsync();

        private static int ReservePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
    }
}
