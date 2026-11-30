# Manual Acceptance Record

- **Student:** Ted Emmanuel M. Balaba (2024301390)
- **Date:** 2026-11-30 (Asia/Manila)
- **Environment:** Windows desktop; Avalonia client; local PostgreSQL 18 disposable database equipment_borrowing_test.

## MA6-01 — Desktop responsiveness

**Required method:** human interaction and observation. The instructor's procedure explicitly says no UI automation for this case.

**Prepared environment used:** The API ran on 127.0.0.1:5080 against the dedicated _test database. The desktop client pointed to a loopback proxy on 127.0.0.1:5081. scripts/delayed-api-proxy.mjs added a two-second delay before forwarding each request; when the upstream API was stopped, it closed the connection without an HTTP response. The database held the fictitious S1-S4/E1-E7 fixture at D = 2026-11-15 (Asia/Manila). The API, proxy, and desktop processes have since been stopped.

For a repeatable local setup, migrate the disposable database by starting the API once, load the fixture, then use separate terminals:

~~~powershell
# API terminal: use only a disposable database ending in _test.
$env:ConnectionStrings__EquipmentBorrowing = "Host=localhost;Port=5432;Database=equipment_borrowing_test;Username=<test-user>;Password=<local-secret>"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5080"
dotnet run --project EquipmentBorrowing.Api
~~~

Run scripts/Reset-TestDatabase.ps1 -WhatIf first, then run it with -Confirm to reset and seed. In a separate terminal start node scripts/delayed-api-proxy.mjs. Start the desktop with Api__BaseUrl=http://127.0.0.1:5081/.

For the reset terminal, set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING to the same disposable _test database connection before invoking the reset script. The actual test run recorded the fixture reset and fresh psql readback in docs/evidence/acceptance/dataset-reset-readback.md.

| Step | Expected | Human observation | Status |
| --- | --- | --- | --- |
| Click Refresh / Retry while the delay proxy is active; switch tabs or interact while requests wait. | A loading/connecting message appears, the desktop remains responsive, and the message clears after the response. | The student reported the desktop was responsive and confirmed seeing the connecting/sending message followed by “Records refreshed from the API.” | Passed |
| Stop the upstream API, click Refresh / Retry, and wait. | The desktop gives an understandable unreachable-API message; no unintended writes occur. | The student reported “Could not be reached.” The direct PostgreSQL snapshot while the API was stopped remained 4 students, 7 equipment rows, and 4 borrowings. | Passed |
| Restart the API and click Refresh / Retry. | Data reloads and the success message appears. | The student reported “Its back” and confirmed the success message “Records refreshed from the API.” | Passed |

**MA6-01 result:** Passed. The human observation covered delayed responsiveness, the loading and recovery messages, the unreachable-API message, and successful recovery. A direct database read during the stop confirmed the initial data counts and relevant availability state were unchanged.

These steps were performed by the student without UI automation. The reported messages and behavior are recorded above.

## MA6-02 — Independent API and synchronization

**Expected:** A separately started API and its OpenAPI contract work independently; an independent HTTP client makes one persisted change; refreshing the desktop shows that same change; source inspection confirms HTTP-only desktop data access.

| Evidence item | Observed result | Status |
| --- | --- | --- |
| API started independently of Avalonia | The ASP.NET Core process was started separately on 127.0.0.1:5080 before the Avalonia client. | Observed |
| OpenAPI consistency | Direct GET /openapi/v1.json returned HTTP 200, OpenAPI 3.1.1, 11 paths, and all 16 operations. | Observed; docs/evidence/acceptance/openapi-v1.json |
| Independent catalog read | Direct GET /api/v1/equipment returned HTTP 200 and all seven fixture codes EQ-001 through EQ-007. | Observed; docs/evidence/acceptance/cross-client-refresh-read.md |
| Independent write and fresh database read | Separate HTTP client created EQ-MA6-02 with HTTP 201; a new psql query confirmed ID 8, code/name/description, and IsAvailable=true. | Observed; docs/evidence/acceptance/cross-client-refresh-read.md |
| Desktop refresh reflects the independent write | EQ-MA6-02 appears in the desktop after the person clicks Refresh / Retry. | The student reported, “It appears.” |
| HTTP-only architecture | EquipmentBorrowing.Desktop directly references Contracts and Application; Domain arrives transitively through Application. It does not reference Infrastructure or use EF Core/Npgsql/DbContext. HTTP access is registered in App.axaml.cs and goes through EquipmentBorrowingApiClient. | Source inspection |

**MA6-02 result:** Passed. The independent HTTP create, fresh PostgreSQL readback, and human desktop refresh all agreed.

Both manual cases passed. The independent-write evidence uses a unique fictitious test code; the row remained only in the disposable test database and was cleared by the final fixture reset.
