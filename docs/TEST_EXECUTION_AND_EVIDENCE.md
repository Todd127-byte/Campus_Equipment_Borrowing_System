# Test Execution and Evidence

## Execution summary

- Date: 2026-11-29 (Asia/Manila)
- Environment: Windows 11, .NET SDK 10.0.401
- API base URL used for a live diagnostic: http://127.0.0.1:5082
- PostgreSQL: no test connection configured
- psql: not installed or available on PATH
- Database data before/after: not available; no database-backed mutation was run
- UI screenshots: not captured

The instructor's standardized T01-T08 procedures require the controlled PostgreSQL dataset and, for T07-T08, a desktop walk and recovery/restart checks. Those procedures are marked Not Run below. The in-memory HTTP tests and the live HTTP error probe are partial development checks only.

## Build and automated checks

| Check | Actual result | Evidence |
| --- | --- | --- |
| dotnet build EquipmentBorrowing.slnx --no-restore | Passed, 0 warnings and 0 errors | Build output in the current Codex run |
| dotnet test EquipmentBorrowing.slnx --no-restore | Passed: 25, failed: 0, skipped: 4, total: 29 | Test runner output in the current Codex run |
| PostgreSQL integration tests | Skipped: EQUIPMENT_BORROWING_TEST_CONNECTION_STRING is unset | Four PostgreSqlIntegrationTests facts were skipped |
| API contract tests | Passed: 6 in-memory HTTP tests | EquipmentBorrowing.Tests/ApiEndpointTests.cs |
| PowerShell acceptance scripts | Parsed successfully | Reset-LegacyTestDatabase.ps1 and Set-CheckoutFaultInjection.ps1 |

The first full test attempt after adding typed API error categories failed because existing xUnit assertions required the exact InvalidOperationException type. The typed errors correctly derive from InvalidOperationException. The tests were updated to accept derived InvalidOperationException values with ThrowsAnyAsync. The full suite then passed with the four PostgreSQL facts skipped.

## T01 - Independent API reads and OpenAPI

- Expected: independent API reads match the controlled dataset; arrays, empty/missing resources, 404/405 behavior, and all 16 OpenAPI operations are correct.
- Actual: the runtime OpenAPI 3.1.1 document was retrieved at the documented launch-profile URL and showed all 16 operations across 11 paths; the retrieved document is saved at docs/openapi-v1.json. A live probe checked an unknown route (404), wrong method (405), invalid and unsupported query values (400), a protected equipment field (400), and an unavailable database response (safe 500). No controlled-dataset PostgreSQL reads ran.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.OpenApi_lists_all_sixteen_operations_and_safe_server_errors; docs/evidence/api-probes/api-probe-results.md.

## T02 - Student registration, updates, eligibility, and uniqueness

- Expected: student create/edit/eligibility, duplicate rejection, relationship retention, and PostgreSQL persistence.
- Actual: the in-memory HTTP contract test checked search, missing student, blank input, create 201/Location/default eligibility, update, duplicate 409, and idempotent eligibility. PostgreSQL persistence, history preservation, and restart were not observed.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.Student_routes_validate_search_registration_updates_and_eligibility.

## T03 - Equipment registration, updates, and protected state

- Expected: create/edit/uniqueness, unavailable history retention, and PostgreSQL state.
- Actual: the in-memory HTTP contract test checked available filtering, invalid boolean, create 201/default available, duplicate 409, protected availability field rejection, and update.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.Equipment_routes_reject_protected_availability_and_report_duplicates.

## T04 - Single checkout and return

- Expected: valid checkout, server-owned dates, missing/business conflicts, return, repeat rejection, and persistence.
- Actual: the in-memory HTTP contract test checked 201, server-generated borrowed date, return date, returned status, repeated-return 409, histories, combined search, and empty results. PostgreSQL persistence and restart were not observed.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.Single_checkout_return_and_history_use_server_owned_dates.

## T05 - Multi-item checkout and atomic rollback

- Expected: success at limit boundary, over-limit rejection, invalid requests, injected failure, and fresh-connection verification that no partial row or availability change persisted.
- Actual: in-memory HTTP checks covered one-item and duplicate rejection, missing references, ineligible student, multi-item success, unavailable equipment, and limit boundaries. The PostgreSQL fault trigger script was not installed and no fresh database state was read.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.Multi_item_checkout_validates_references_availability_and_borrowing_limit; scripts/install-checkout-fault.sql; scripts/remove-checkout-fault.sql.

## T06 - Histories, search, filters, and sort

- Expected: complete controlled histories, partial case-insensitive search across all fields, status/date filters, combined filters, stable sort, empty and invalid query behavior.
- Actual: in-memory API tests checked student/equipment histories, returned status, case-insensitive name search, status filtering, and empty result. The existing workflow tests cover field search and date sorting. No controlled PostgreSQL execution was run.
- PostgreSQL before/after: no change expected; database state was not inspected.
- Formal status: Not Run.
- Evidence: ApiEndpointTests.Single_checkout_return_and_history_use_server_owned_dates; EquipmentBorrowing.Tests/BorrowingWorkflowTests.cs.

## T07 - Avalonia HTTP integration

- Expected: API independent of Avalonia; desktop HTTP-only access; UI management, checkout, return, histories, refresh, and independent API changes reflected in the UI.
- Actual: the full solution built. Source inspection confirms Desktop references Contracts/Application/Domain and no Infrastructure, EF Core, Npgsql, DbContext, or direct PostgreSQL connection code. No interactive desktop walkthrough, independent-write refresh, or screenshot was captured.
- PostgreSQL before/after: not observed.
- Formal status: Not Run.
- Evidence: EquipmentBorrowing.Desktop/EquipmentBorrowing.Desktop.csproj; EquipmentBorrowing.Desktop/App.axaml.cs; EquipmentBorrowing.Desktop/Services/EquipmentBorrowingApiClient.cs; docs/evidence/api-probes/README.md.

## T08 - Unreachable API versus server/database error and recovery

- Expected: no HTTP response when API is stopped; a safe received 500 when API runs against a disposable invalid database; recovery and persisted data after restarts.
- Actual: the API was started with startup migrations disabled and a deliberately unavailable database endpoint. GET /api/v1/students returned HTTP 500 with {"code":"server_error","message":"The server could not complete the request. Try again after checking the service status."}. The response contained no password, connection string, or stack trace. The API-stopped desktop case, restore/retry, mutation state, and process restart persistence were not run.
- PostgreSQL before/after: no database writes or state inspection.
- Formal status: Not Run.
- Evidence: docs/evidence/api-probes/api-probe-results.md.

## Failures, corrections, and retests

- Initial full run: 11 failed, 14 passed, 4 skipped. The failure was limited to exact-type assertions after application services began throwing typed subclasses of InvalidOperationException for API status mapping.
- Correction: changed those assertions to ThrowsAnyAsync<InvalidOperationException>, preserving the existing base exception contract while allowing meaningful API error categories.
- Retest: 25 passed, 0 failed, 4 skipped. PostgreSQL remained unavailable, so the skipped tests are not counted as passes.

## Remaining evidence to capture in the student's PostgreSQL environment

Use the documented disposable database and controlled data reset. For every mutation, record relevant SQL state immediately before and after using a fresh connection. Capture the T05 failed batch response plus fresh row and availability queries. Capture T07 desktop screens and a code walkthrough. For T08 capture the no-response state while API is stopped, the distinct received 500, recovery, and a fresh persisted-data read after restart. Redact secrets. Screenshots alone do not prove persistence or rollback.

