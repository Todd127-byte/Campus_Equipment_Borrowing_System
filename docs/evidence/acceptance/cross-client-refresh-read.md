# MA6-02 API-Independent Read Evidence

- **Date:** 2026-11-30 (Asia/Manila)
- **Host:** 127.0.0.1:5080
- **Database:** isolated equipment_borrowing_test on loopback PostgreSQL 18

The API was launched as its own ASP.NET Core process before the Avalonia client was started. It was configured to use the isolated test database. The API process remained available independently of desktop startup.

| Request | Observed result |
| --- | --- |
| GET /openapi/v1.json | HTTP 200; OpenAPI 3.1.1; 11 paths; 16 operations |
| GET /api/v1/equipment | HTTP 200; 7 fixture equipment rows: EQ-001 through EQ-007 |
| POST /api/v1/equipment | HTTP 201; created EQ-MA6-02, Independent API Check, available=true, using a separate HTTP client |
| Follow-up GET /api/v1/equipment | HTTP 200; 8 rows; returned the newly created EQ-MA6-02 row. |
| Fresh psql read after POST | Counts changed from 4/7/4 (students/equipment/borrowings) to 4/8/4. Row ID 8 has code EQ-MA6-02, normalized code EQ-MA6-02, description retained, and IsAvailable=true. |

The returned OpenAPI document is retained as [openapi-v1.json](openapi-v1.json). Automated ApiEndpointTests also asserts that the runtime OpenAPI document contains all sixteen API contracts.

The POST response is retained as [independent-api-equipment-write.json](independent-api-equipment-write.json). The HTTP mutation and psql readback are recorded; the student confirmed EQ-MA6-02 appeared after the desktop refresh, as recorded in docs/manual-acceptance.md.
