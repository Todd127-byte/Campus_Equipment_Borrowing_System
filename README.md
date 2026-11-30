# Campus Equipment Borrowing System

This repository contains a .NET 10 application for managing campus equipment and student borrowing. The Avalonia desktop app uses an independently runnable ASP.NET Core API, which owns business coordination and PostgreSQL persistence. The solution includes automated HTTP and PostgreSQL verification, process-restart coverage, and recorded manual desktop acceptance.

The system manages students and equipment, checks borrowing eligibility, records single-item and multi-item checkouts, processes returns, and provides borrowing history and search. The desktop communicates with the API over HTTP; it does not connect to PostgreSQL directly.

## Technology stack

- C# and .NET 10
- Avalonia UI 12 with CommunityToolkit.Mvvm
- ASP.NET Core Minimal APIs and JSON over HTTP
- Entity Framework Core, Npgsql, and PostgreSQL
- xUnit for automated tests

## How the application is structured

```text
Avalonia Desktop
    | JSON over HTTP
    v
ASP.NET Core API (/api/v1)
    | application services and repository interfaces
    v
Infrastructure (EF Core / Npgsql)
    |
    v
PostgreSQL
```

| Project | Responsibility |
| --- | --- |
| `EquipmentBorrowing.Desktop` | Avalonia user interface and asynchronous API client. It displays loading, success, connection-error, and server-error states. It does not automatically retry a write whose result is unknown. |
| `EquipmentBorrowing.Api` | ASP.NET Core Minimal API, HTTP validation and responses, OpenAPI document, dependency setup, and application startup. |
| `EquipmentBorrowing.Contracts` | Request and response types shared across the HTTP boundary. |
| `EquipmentBorrowing.Application` | Use-case services and repository interfaces for student/equipment management, eligibility, checkout, returns, and borrowing queries. |
| `EquipmentBorrowing.Domain` | Core entities and borrowing rules. |
| `EquipmentBorrowing.Infrastructure` | PostgreSQL repositories, EF Core configuration, and database migrations. |
| `EquipmentBorrowing.Tests` | xUnit unit, API, persistence, and acceptance scenario tests. PostgreSQL scenarios use the real PostgreSQL provider and HTTP pipeline. |
| `EquipmentBorrowing.Demo` | Existing demonstration project. |

The desktop references the shared Contracts and Application projects; Domain types are available through the Application reference. It does not reference Infrastructure, EF Core, Npgsql, or a database connection. The API exposes its versioned routes under `/api/v1`. See the [API endpoint reference](docs/API_ENDPOINT_REFERENCE.md) and [architecture explanation](docs/ARCHITECTURE_EXPLANATION.md) for route and design details.

## Requirements

- .NET 10 SDK
- PostgreSQL and a database role with the permissions needed to apply migrations
- `psql` on `PATH` only when running a controlled dataset reset script
- Node.js only when running the optional delayed API proxy for a manual desktop check

Docker is not required. Keep database passwords in local environment variables or user secrets; do not commit real credentials.

## Create a local database

Create a PostgreSQL database and an application role. For ordinary development, a database such as `equipment_borrowing` is suitable. For automated integration tests or manual acceptance data, create a separate disposable database whose name ends in `_test`, such as `equipment_borrowing_test`.

The API reads its connection string in this order:

1. `EQUIPMENT_BORROWING_CONNECTION_STRING`
2. `ConnectionStrings__EquipmentBorrowing`
3. `ConnectionStrings:EquipmentBorrowing`

Set the application connection string in the API terminal. Replace the placeholders with local values:

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<local-password>"
```

On startup, the API applies the active PostgreSQL migrations by default. It does not load demo records unless `Database:SeedSampleData=true` is configured. The committed API settings contain no database password.

## Run the API and desktop

From the repository root, start the API in one terminal:

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<local-password>"
dotnet run --project EquipmentBorrowing.Api
```

The included launch profile listens at `http://localhost:5080`. The API can run without the desktop. Its machine-readable OpenAPI document is at `http://localhost:5080/openapi/v1.json`; a checked-in copy is in [docs/openapi-v1.json](docs/openapi-v1.json).

After the API is running, start the desktop in a second terminal:

```powershell
$env:Api__BaseUrl = "http://localhost:5080/"
dotnet run --project EquipmentBorrowing.Desktop
```

The desktop reads `Api:BaseUrl` from `EquipmentBorrowing.Desktop/appsettings.json`. The environment variable shown above or an uncommitted `appsettings.Local.json` can override it. Successful writes refresh the displayed records. A failed connection is shown separately from an HTTP error returned by a reachable API. If a write may have succeeded but its response was lost, refresh and inspect the resulting state before deciding whether to try again.

## Database migrations

The active PostgreSQL migration and model snapshot are under `EquipmentBorrowing.Infrastructure/Persistence/Migrations/PostgreSql`. Older SQLite migration sources remain as history and are excluded from the active migration assembly. The application does not copy SQLite data into PostgreSQL.

Ordinarily, starting the API applies migrations automatically. To inspect or apply them manually from the repository root:

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<local-password>"
dotnet tool restore
dotnet tool run dotnet-ef migrations list --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api
dotnet tool run dotnet-ef database update --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api
```

After changing the EF Core model, create a migration with:

```powershell
dotnet tool run dotnet-ef migrations add MigrationName --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api --output-dir Persistence/Migrations/PostgreSql
```

## Keep test and application databases separate

The application and test suites use different connection variables:

| Variable | Used by | Safety requirement |
| --- | --- | --- |
| `EQUIPMENT_BORROWING_CONNECTION_STRING` | A normally running API | Point it at the intended development or acceptance database. |
| `EQUIPMENT_BORROWING_TEST_CONNECTION_STRING` | PostgreSQL automated tests and dataset reset scripts | Point it only at a dedicated, disposable database whose name ends in `_test`. |

Do not set the application connection variable while running isolated PostgreSQL acceptance tests. The test fixture rejects that configuration to prevent an API test host from accidentally using the application database. The `_test` suffix check is a guard; it does not prove the database is disposable. Never use a personal, shared classroom, or production database for tests or resets.

Each PostgreSQL scenario creates a random schema inside the dedicated `_test` database, applies the production migration to that schema, seeds test data, and drops only that schema at cleanup. The tests use fresh contexts for database readback. They do not use SQLite or in-memory repositories as proof of PostgreSQL behavior.

## Load the controlled acceptance dataset

The controlled fixture uses the fixed reference date **D = 2026-11-15 (Asia/Manila)**. It contains four fictional students, seven equipment records, and four borrowing records with dates relative to D. The complete fixture and expected states are in [the database testing guide](docs/database-testing.md).

For a supervised desktop run, first point the API at the disposable `_test` database and start it once so that migrations create the tables in the database's `public` schema. Then set the test connection variable and preview the reset:

```powershell
$env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_test;Username=<test-user>;Password=<local-password>;Pooling=false"
.\scripts\Reset-TestDatabase.ps1 -WhatIf
```

If the preview names the intended disposable database, load the fixture:

```powershell
.\scripts\Reset-TestDatabase.ps1 -Confirm
```

The reset script truncates and reloads the tables in the database's `public` schema. It checks for the `_test` suffix and requires confirmation. Use it only with a database created exclusively for testing. Automated scenarios do not use this reset script; they create and clean up their own random schemas.

The repository also retains a relative-date dataset reset and a checkout-fault script for reproducing earlier API scenarios. `scripts/Reset-LegacyTestDatabase.ps1` loads that older dataset. `scripts/Set-CheckoutFaultInjection.ps1` installs or removes the controlled rollback trigger. Use these scripts only against a disposable `_test` database.

## Build and run automated tests

Restore packages and build the solution:

```powershell
dotnet restore EquipmentBorrowing.slnx
dotnet build EquipmentBorrowing.slnx --no-restore
```

Run the full suite without PostgreSQL to execute tests that do not require a database:

```powershell
dotnet test EquipmentBorrowing.slnx --no-restore
```

PostgreSQL integration scenarios are skipped when `EQUIPMENT_BORROWING_TEST_CONNECTION_STRING` is not set. To execute those scenarios, set the test connection string, make sure the application connection variable is absent, then run the test project:

```powershell
Remove-Item Env:EQUIPMENT_BORROWING_CONNECTION_STRING -ErrorAction SilentlyContinue
$env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_test;Username=<test-user>;Password=<local-password>;Pooling=false"
dotnet test EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj --no-restore
```

The test role needs permission to create schemas in that dedicated database. The test fixture applies migrations within its generated schema and removes the schema afterward. A test run without the test connection string does not verify PostgreSQL constraints, transactions, or persisted state.

## Verification coverage

The automated suite covers the specified use cases TC6-U01–U09 and TC6-U12–U16 through the real HTTP pipeline and PostgreSQL. It also covers TC6-E01–E08, with E07 divided into three cases for no response, a received server error, and a committed write whose response is lost. TC6-E08 stops and restarts a separate API process, then checks persisted state through fresh database and API reads.

The two manual acceptance cases require a person to use the desktop:

- **MA6-01:** observe the delayed refresh, keep the window responsive, stop the API to check the connection message, then restart the API and check recovery.
- **MA6-02:** verify that equipment created through an independent API request appears in the desktop after refresh.

The delay proxy listens at `127.0.0.1:5081`, forwards to the API at `127.0.0.1:5080`, and waits two seconds before forwarding each request. To run it for a supervised check, start Node.js in another terminal:

```powershell
node .\scripts\delayed-api-proxy.mjs
```

Point the desktop to the proxy while the API is running at port 5080:

```powershell
$env:Api__BaseUrl = "http://127.0.0.1:5081/"
dotnet run --project EquipmentBorrowing.Desktop
```

Do not automate the manual UI actions. The completed human observations and results are recorded in [the manual acceptance record](docs/manual-acceptance.md).

## Results and evidence

The final recorded full regression run passed **53 tests, 0 failed, 0 skipped**. The solution build completed with **0 warnings and 0 errors**. MA6-01 and MA6-02 both passed. The detailed commands, individual case results, limitations, and evidence paths are in the [test execution record](docs/test-execution-record.md). The `lab6-submitted` tag identifies the verified submission revision.

## Project documentation

### Architecture and operation

- [Architecture explanation](docs/ARCHITECTURE_EXPLANATION.md)
- [API endpoint reference](docs/API_ENDPOINT_REFERENCE.md)
- [PostgreSQL schema and integrity rules](docs/database-design.md)
- [Database setup and test isolation](docs/database-testing.md)
- [Database readback queries](docs/database-queries.sql)
- [Demonstration walkthrough](docs/demonstration-guide.md)
- [Controlled acceptance dataset and evidence](docs/evidence/acceptance/README.md)

### Quality and submission records

- [Project assessment](docs/project-assessment.md)
- [Test execution record](docs/test-execution-record.md)
- [Defect and correction record](docs/defect-and-correction-record.md)
- [Requirements traceability](docs/requirements-traceability.md)
- [Manual acceptance results](docs/manual-acceptance.md)
- [Baseline and release record](docs/release-and-baseline.md)
- [Verification evidence index](docs/evidence/README.md)
- [Test output](docs/evidence/test-results/full-regression.trx)

### Historical project records

- [Initial project audit](docs/initial-project-audit.md)
- [Earlier implementation baseline](docs/IMPLEMENTATION_BASELINE_RECORD.md)
- [Earlier API execution and evidence](docs/TEST_EXECUTION_AND_EVIDENCE.md)
- [Earlier API probe evidence](docs/evidence/api-probes/README.md)
- [Historical verification index](docs/evidence/historical-verification-index.md)
- [Earlier use-case traceability](docs/TRACEABILITY_MATRIX.md)

The supplied Lab 5 API reference pointed to an official Lab 4 use-case suite that was not available during the earlier audit. The repository's existing use-case suite was retained as the local reference; the audit records this limitation.

## Troubleshooting

- **The API fails during startup:** check that PostgreSQL is running, the database exists, and the API connection string is correct. Startup migrations are enabled by default.
- **The desktop cannot reach the API:** start the API and confirm `Api:BaseUrl` or `Api__BaseUrl` points to the correct port and trailing-slash URL.
- **The desktop receives HTTP 500:** the API was reachable but failed the request. Inspect API logs and database setup; error responses do not include credentials or stack traces.
- **A write reports an unknown outcome:** refresh the data and inspect PostgreSQL before retrying, since the server may have committed the write before its response was lost.
- **PostgreSQL tests are skipped:** set `EQUIPMENT_BORROWING_TEST_CONNECTION_STRING` to a dedicated disposable `_test` database and rerun the test project.
- **The test fixture refuses to start:** remove `EQUIPMENT_BORROWING_CONNECTION_STRING` from the test process and confirm the database name ends in `_test`.
- **A reset script refuses to run:** verify the test connection string, database suffix, `psql` installation, and confirmation prompt. The scripts deliberately refuse databases without the `_test` suffix.
- **Only SQLite or in-memory tests ran:** those tests do not establish PostgreSQL behavior. Use the dedicated PostgreSQL test command above for database claims.
