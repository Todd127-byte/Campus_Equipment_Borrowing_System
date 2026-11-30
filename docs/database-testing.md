# PostgreSQL Test Setup

## Isolation model

PostgreSQL assertions use the Npgsql provider and an actual PostgreSQL 18 server. Tests require a separately created database with a name ending in _test. Set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING only in the test process. The shared fixture refuses to proceed if the application's EQUIPMENT_BORROWING_CONNECTION_STRING is also set, and it refuses database names without the _test suffix.

For each PostgreSQL test, PostgreSqlTestDatabase creates a random equipment_borrowing_test_<guid> schema, migrates the production PostgreSQL model into that schema, seeds only that schema, and drops only that schema on disposal. The API host and fresh verification DbContexts receive a connection string with that schema as SearchPath. Tests do not connect to the application's database. Connection pooling is disabled to keep schema cleanup deterministic.

The recorded run used a disposable PostgreSQL 18 cluster bound only to 127.0.0.1:55432, database equipment_borrowing_test, and local trust role lab6_test. The normal installed PostgreSQL service was not used. No password or real-user data is stored in the repository. The temporary server was stopped after use; its data directory remains under the user's temp directory for optional inspection.

For supervised manual acceptance, the API can migrate the disposable database's public schema once, then scripts/Reset-TestDatabase.ps1 loads the fixed-date fixture. The reset script checks the database suffix and requires confirmation; run -WhatIf first. Its SQL truncates the default schema, so use it only on a database created exclusively for testing. Automated cases do not use this reset script; they use random per-test schemas.

The reset script was run against the disposable database after the desktop checks. A fresh psql read returned 4 students, 7 equipment rows, and 4 borrowings with the documented D-relative dates. The readback is in docs/evidence/acceptance/dataset-reset-readback.md.

## Deterministic date and fixture

The fixed local date is **D = 2026-11-15 (Asia/Manila, UTC+08:00)**. FixedReferenceClock supplies this date to the ASP.NET Core test host and the checkout/return decisions. Fixture construction goes through AcceptanceFixtureData; API requests resolve numeric IDs through HTTP responses rather than assuming ID values.

| Student | Number | Eligibility | History at D |
| --- | --- | --- | --- |
| S1 Ada Cruz | ST-100 | Eligible | E1 active; E3 returned |
| S2 Ben Diaz | ST-200 | Ineligible | None |
| S3 Cara Lim | ST-300 | Eligible | E4 and E5 active |
| S4 Dani Ong | ST-400 | Eligible | None |

| Equipment | Code | Name | Availability | Borrowing facts |
| --- | --- | --- | --- | --- |
| E1 | EQ-001 | Camera | Unavailable | S1; borrowed D-9; due D-1 |
| E2 | EQ-002 | Laptop | Available | None |
| E3 | EQ-003 | Projector | Available | S1 returned; borrowed D-8; due D+2; returned D-2 |
| E4 | EQ-004 | Tablet | Unavailable | S3 active; borrowed D-7; due D+2 |
| E5 | EQ-005 | Microphone | Unavailable | S3 active; borrowed D-7; due D+2 |
| E6 | EQ-006 | Tripod | Available | None |
| E7 | EQ-007 | Speaker | Available | None |

Identifiers and names are fictitious. Each test resets or creates its own schema. The limit-boundary objective resets between each subcase.

## Test commands

~~~powershell
dotnet restore EquipmentBorrowing.slnx
dotnet build EquipmentBorrowing.slnx --no-restore
$env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing_test;Username=<test-user>;Password=<local-secret>;Pooling=false"
dotnet test EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj --no-restore
~~~

Do not set EQUIPMENT_BORROWING_CONNECTION_STRING for the test run. Never use a personal, classroom, or production database. The test fixture's suffix check is a guard, not proof that a database is disposable.

## What the evidence proves

- TC6-E01 uses direct Npgsql-backed EF writes and verifies PostgreSQL unique-violation SQLSTATEs.
- TC6-E04 installs a trigger after the borrowing insert. The trigger increments a sequence and raises an exception; the test proves that failure point was reached and verifies no borrowing or availability change through fresh contexts.
- TC6-E05 checks stale HTTP writes, the PostgreSQL partial unique active-equipment index, and two competing HTTP requests.
- TC6-E07b and TC6-E07c inspect state after a real API request; a failure response alone is not treated as rollback proof.
- TC6-E08 creates a fresh DbContext after process shutdown, starts a new API process, and reads the persisted student, equipment, and borrowing again.

In-memory repositories and transport doubles are limited to the behaviors they isolate. They are not PostgreSQL evidence. SQLite is not used for PostgreSQL constraint or transaction claims.
