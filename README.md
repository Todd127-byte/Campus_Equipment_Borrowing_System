# Campus Equipment Borrowing System - Lab 5

This repository continues the Lab 4 Avalonia equipment borrowing system. Lab 5 adds an independently runnable ASP.NET Core REST API and changes the desktop application to use asynchronous HTTP. The API owns business coordination and PostgreSQL access.

## Architecture

```text
Avalonia Desktop
    | asynchronous JSON over HTTP
    v
ASP.NET Core API (/api/v1)
    | application services and repository interfaces
    v
EF Core / Npgsql
    v
PostgreSQL
```

The desktop project references the shared JSON contract, Application, and Domain projects. It does not reference Infrastructure, EF Core, Npgsql, or a database connection. PostgreSQL migrations and the original borrowing rules remain in the shared backend projects.

## Projects and technologies

- .NET 10, C#
- Avalonia UI 12 and CommunityToolkit.Mvvm
- ASP.NET Core Minimal APIs and runtime OpenAPI generation
- EF Core 10 and PostgreSQL through Npgsql
- xUnit tests; no testing framework is required to use the API

The solution contains the API, shared Contracts, Desktop, Application, Domain, Infrastructure, Tests, and the existing Demo projects.

## Prerequisites

- .NET 10 SDK
- PostgreSQL server and a database role that can apply migrations
- psql on PATH only when using the controlled acceptance dataset scripts

Docker is not required.

## PostgreSQL setup

Create a PostgreSQL database and application user. For acceptance testing, create a separate database whose name ends in _test, such as equipment_borrowing_test.

Set the API connection string in the API terminal. Keep the real password in a local environment variable or user secret; do not put it in a committed settings file.

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<password>"
```

The API reads EQUIPMENT_BORROWING_CONNECTION_STRING first, followed by ConnectionStrings__EquipmentBorrowing or ConnectionStrings:EquipmentBorrowing. The committed API settings contain an empty connection string. On startup, the API applies the active PostgreSQL migrations. It does not seed demo data by default. Setting Database:SeedSampleData=true opts into the older generic sample rows; use the controlled dataset script below for acceptance testing.

## Run the API independently

From the repository root, in the API terminal:

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<password>"
dotnet run --project EquipmentBorrowing.Api
```

The API listens at http://localhost:5080 using the included launch profile. It can be called with Avalonia closed. The machine-readable OpenAPI document is available at http://localhost:5080/openapi/v1.json; a checked-in copy is in docs/openapi-v1.json. The API reference is in docs/API_ENDPOINT_REFERENCE.md.

## Run Avalonia separately

Start the API first. In a second terminal:

```powershell
$env:Api__BaseUrl = "http://localhost:5080/"
dotnet run --project EquipmentBorrowing.Desktop
```

The desktop reads Api:BaseUrl from EquipmentBorrowing.Desktop/appsettings.json; an environment variable or uncommitted appsettings.Local.json can override it. The UI sends asynchronous requests, refreshes its lists after successful writes, distinguishes an API connection failure from a received HTTP error, and does not automatically retry a mutation whose outcome is unknown.

## Migrations

The PostgreSQL migration and snapshot remain under EquipmentBorrowing.Infrastructure/Persistence/Migrations/PostgreSql. Older SQLite migration sources are retained as history and excluded from the active migration assembly. No SQLite-to-PostgreSQL data copy is performed.

Startup applies migrations automatically. To apply them manually:

```powershell
$env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<password>"
dotnet tool restore
dotnet tool run dotnet-ef migrations list --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api
dotnet tool run dotnet-ef database update --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api
```

Create a later migration after a model change:

```powershell
dotnet tool run dotnet-ef migrations add MigrationName --project EquipmentBorrowing.Infrastructure --startup-project EquipmentBorrowing.Api --output-dir Persistence/Migrations/PostgreSql
```

## Prepare the controlled acceptance dataset

Use only a disposable PostgreSQL database ending in _test. The reset script checks the database name, asks for confirmation, and reads the test connection from EQUIPMENT_BORROWING_TEST_CONNECTION_STRING. It truncates and reloads the database, so do not point it at a personal or shared database.

```powershell
$env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_test;Username=<test-user>;Password=<test-password>"
.\scripts\Reset-Lab5-TestDatabase.ps1 -WhatIf
.\scripts\Reset-Lab5-TestDatabase.ps1 -Confirm
```

The fixture matches S1-S4 and E1-E7 from the instructor reference. Its dates use offsets from the current Asia/Manila local calendar date, as allowed by the reference. The API server's local date should use the same convention.

For T05 rollback testing, install the fault trigger only on that disposable _test database, submit a multi-item checkout containing EQ-006, inspect the borrowing and equipment rows through a fresh PostgreSQL connection, then remove the trigger:

```powershell
.\scripts\Set-Lab5TestFault.ps1 -Action Install -Confirm
# Run the T05 checkout request and inspect PostgreSQL state.
.\scripts\Set-Lab5TestFault.ps1 -Action Remove -Confirm
```

The trigger fails after a borrowing insert is attempted inside the checkout transaction. The script is intentionally separate from the API and does not create a public fault endpoint.

## Build and tests

```powershell
dotnet restore EquipmentBorrowing.slnx
dotnet build EquipmentBorrowing.slnx
dotnet test EquipmentBorrowing.slnx
```

The PostgreSQL integration tests are skipped unless EQUIPMENT_BORROWING_TEST_CONNECTION_STRING points to a disposable database. They create temporary schemas and verify migrations, constraints, persistence, transactions, and concurrency. The API HTTP contract tests use in-memory repositories; they do not prove PostgreSQL persistence or atomic rollback.

The formal T01-T08 run and its evidence are recorded in docs/TEST_EXECUTION_AND_EVIDENCE.md. A blank test record means the acceptance procedure was not run; in-memory checks and an HTTP error probe are not substitutes for fresh PostgreSQL readback.

## Documentation

- API endpoint reference: docs/API_ENDPOINT_REFERENCE.md
- Architecture explanation: docs/ARCHITECTURE_EXPLANATION.md
- Implementation baseline record: docs/IMPLEMENTATION_BASELINE_RECORD.md
- Traceability matrix: docs/TRACEABILITY_MATRIX.md
- T01-T08 execution and evidence: docs/TEST_EXECUTION_AND_EVIDENCE.md
- Lab 5 evidence requirements: docs/evidence/lab5/README.md
- Initial project audit: docs/lab5-initial-project-audit.md

The official Lab 4 use-case suite is linked from the supplied Lab 5 reference. The linked copy was not accessible during this run; the repository's Activity 4 use-case suite was preserved and used as the local implementation guide. Compare it with the official copy if its wording or rules differ.

## Troubleshooting

- API fails during startup: Check the connection string and make sure the database exists. For the T08 invalid-database test only, set Database__ApplyMigrationsOnStartup=false so the API can start and return a safe 500 on a database-backed request.
- Desktop says the API cannot be reached: Start the API and check Api:BaseUrl / Api__BaseUrl.
- Desktop reports HTTP 500: The API returned a response; inspect server logs and PostgreSQL setup. The response body does not include credentials or stack traces.
- A mutation reports unknown outcome: Refresh the current data and inspect PostgreSQL before retrying.
- PostgreSQL tests are skipped: Set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING to a disposable database and run dotnet test again.
- The reset script refuses to run: Use a dedicated database whose name ends in _test; the script deliberately refuses other names.
