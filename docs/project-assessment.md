# Project Assessment and Verification Closeout

Assessment date: 2026-11-30 (Asia/Manila)
Repository: `Campus_Equipment_Borrowing_System`
Inspection baseline: `5a405d12423f4bd5006a4e7586501c80dc63f0a8` on `main`; working tree was clean before this assessment.

## Existing architecture

The solution continues the Lab 4/5 application and targets .NET 10. Projects include `EquipmentBorrowing.Api`, `EquipmentBorrowing.Contracts`, `EquipmentBorrowing.Desktop` (Avalonia), `EquipmentBorrowing.Domain`, `EquipmentBorrowing.Application`, `EquipmentBorrowing.Infrastructure`, `EquipmentBorrowing.Tests`, and the existing Demo. The API owns ASP.NET Core Minimal API routing, application-service composition, EF Core/Npgsql, migrations, and PostgreSQL access. The desktop calls the API through `EquipmentBorrowingApiClient`; it does not reference the Infrastructure project.

The API maps the sixteen Lab 5 contracts at `/api/v1`, produces runtime OpenAPI, validates request JSON and query values, and maps known exceptions to safe HTTP responses. Application services retain student and equipment management, eligibility, single and batch checkout, return, history, search, filters, and stable sorting. The PostgreSQL repository uses transactions and row locks for batch checkout and handles an indeterminate commit outcome separately. The PostgreSQL initial migration and existing relationships are in Infrastructure.

## Tests and evidence at the inspection baseline

- `BorrowingWorkflowTests.cs`: 18 in-memory application workflow tests.
- `ApiEndpointTests.cs`: 6 `WebApplicationFactory` tests, but they replace the repositories with in-memory repositories. These exercise the HTTP pipeline; they do not prove PostgreSQL state.
- `PostgreSqlIntegrationTests.cs`: 4 tests using a random PostgreSQL schema for migrations, constraints, rollback, concurrency, management, and history. They require `EQUIPMENT_BORROWING_TEST_CONNECTION_STRING`.
- `SqlitePersistenceTests.cs`: 1 SQLite persistence test. It remains useful for SQLite-only behavior but is not evidence for PostgreSQL constraints or rollback.
- Lab 5 documents and API probe evidence exist. There is not yet a Lab 6 execution record, defect log, traceability matrix, database test guide, or manual acceptance record.

## Gaps identified at baseline

1. The existing HTTP tests cover groups of routes, not every exact TC6 procedure, and most use in-memory repositories rather than the required controlled PostgreSQL fixture.
2. The PostgreSQL tests are service-level rather than real HTTP-through-PostgreSQL tests. They do not seed the exact S1-S4/E1-E7 fixture or verify every required API result and persisted row.
3. Business dates are read from `DateTime.Today` through static `BorrowingRules` members. The required fixed local reference date D cannot currently be injected into the full API pipeline.
4. The PostgreSQL test helper creates and drops random schemas but does not verify that its connection targets a dedicated database ending in `_test`.
5. Client tests do not yet cover the three TC6-E07 outcomes (no HTTP response, received safe 500, and lost acknowledgement without automatic retry).
6. No automated fresh-connection coverage covers the full TC6-E08 sequence, and no supervised API process restart or MA6-01/MA6-02 desktop evidence is present.
7. No Lab 5 tag exists. Git history currently identifies `5a405d12423f4bd5006a4e7586501c80dc63f0a8` (`Update`) on `main`, with Lab 4 commits in its ancestry. The repository history is verifiable, but it does not by itself prove which snapshot was actually submitted for Lab 5.

No new production behavior defect was confirmed by source inspection. The first full baseline run against the newly created isolated PostgreSQL test database found one test failure: a test expected the exact base `InvalidOperationException` while a duplicate registration correctly produced its derived `BusinessRuleConflictException`. The four related assertions were corrected to check the specific conflict exception, and that PostgreSQL test passed on targeted retest. This is an assertion correction to the existing exception contract, not a changed application result.

## Environment observed

The installed default PostgreSQL service is running but requires a password that was not available, so its authentication and data were left untouched. A separate temporary PostgreSQL 18 cluster was initialized under the current user's temp directory, bound only to `127.0.0.1:55432`, with a disposable `equipment_borrowing_test` database. The test role uses local trust authentication only within that loopback-only temporary instance. No production/development database was used and no credential value is recorded here.

## Implementation approach followed

1. Added injectable `TimeProvider` support to checkout and return decisions and registered the system provider for production.
2. Extracted a PostgreSQL schema fixture and configured a real `WebApplicationFactory` to use that schema and the actual HTTP pipeline, with fresh contexts for state assertions.
3. Used the suite's fixed D and relative fixture dates. Tests resolve student and equipment IDs through HTTP responses.
4. Added named scenarios for TC6-U01–U09/U12–U16 and TC6-E01–E08, using PostgreSQL wherever required and documenting the limits of transport-only cases.
5. Validated the target database name before creating test schemas and scoped cleanup to each generated schema.
6. Recorded executed outcomes and completed MA6-01 and MA6-02 with human observations.

## Files changed and added

- `EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs`, `ReturnEquipmentService.cs`, and API DI composition for the testable clock.
- `EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj`, the PostgreSQL helper/tests, and the new Lab 6 scenario, fixture, and client tests.
- `README.md` and the project assessment, execution, defect, traceability, database, manual acceptance, and release records under `docs/`.
- `docs/evidence/acceptance/` for genuine test output, HTTP results, database readbacks, and supervised desktop evidence.

## Verification closeout

The gaps above were the initial inspection findings; they were addressed as follows:

- Added an injectable TimeProvider for checkout and return date decisions, with a fixed Asia/Manila clock for the test host.
- Added a shared PostgreSQL test database/schema helper that requires a dedicated _test database, guards against accidental application connection configuration, migrates the real PostgreSQL model, and drops only each generated schema.
- Added the fixed D = 2026-11-15 fixture and real HTTP/PostgreSQL xUnit scenarios for all 14 required use cases and eight edge-case objectives. E07 is covered by three independently asserted transport/server/unknown-outcome subcases.
- Added an actual API process restart harness for E08. Fresh database contexts and, after restart, fresh API requests verified the stored student, equipment, borrowing, and return state.
- Added a delayed local proxy and fixed-date manual dataset setup for the desktop acceptance work.
- Added execution, defect, traceability, database setup, manual acceptance, baseline/release, and evidence records.

The final automated test-project run passed **53 tests, 0 failures, 0 skips**. The TRX and runtime OpenAPI capture are stored under `docs/evidence/test-results/` and `docs/evidence/acceptance/`. The initial baseline assertion mismatch and test-harness mistakes are recorded in [the defect and correction record](defect-and-correction-record.md); no product defect remained in the final automated run.

MA6-01 and MA6-02 passed with recorded human observations, independent HTTP requests, fresh PostgreSQL readback, and source boundary inspection. The `lab6-submitted` tag points to the verified revision.

## Test architecture implemented

The xUnit tests are labelled by TC6 scenario ID. For API and database scenarios, the suite creates a unique schema inside the disposable `_test` database, applies the existing PostgreSQL migration, seeds the fixed-date fixture, and starts a `WebApplicationFactory<Program>` using that schema. Persisted state is inspected with a newly created context or an independent Npgsql connection. The host is disposed and only that generated schema is dropped. Deterministic HTTP handlers cover client-only transport simulation. Existing tests remain regression checks; SQLite and in-memory tests are not counted as PostgreSQL evidence.
