# API Endpoint Reference

Base prefix: /api/v1  
Request and response format: JSON, UTF-8  
OpenAPI: /openapi/v1.json

## Contract conventions

Student and equipment IDs are opaque string values returned by the API. In the current database they are decimal strings for stable integer keys; clients must not send student numbers or equipment codes in their place. Borrowing IDs are GUID strings. Dates are calendar dates formatted YYYY-MM-DD in the documented Asia/Manila local-calendar convention.

Student response:

```json
{
  "id": "1",
  "studentNumber": "ST-100",
  "fullName": "Ada Cruz",
  "contact": null,
  "isEligible": true
}
```

Equipment response:

```json
{
  "id": "101",
  "equipmentCode": "EQ-001",
  "name": "Camera",
  "description": null,
  "isAvailable": false
}
```

Borrowing response:

```json
{
  "id": "c967a66a-48a4-4c31-830e-a878f4044818",
  "studentId": "1",
  "equipmentId": "101",
  "borrowedDate": "2026-11-29",
  "expectedReturnDate": "2026-12-01",
  "returnedDate": null,
  "status": "Active",
  "studentNumber": "ST-100",
  "studentName": "Ada Cruz",
  "equipmentCode": "EQ-001",
  "equipmentName": "Camera"
}
```

Optional contact and description may be omitted or null. In update requests, null clears the optional value. New students start eligible and new equipment starts available. Requests cannot set IDs, availability, borrowing dates, return dates, or borrowing status. Unknown request properties are rejected with 400.

Error responses use this shape:

```json
{ "code": "conflict", "message": "The requested operation conflicts with the current borrowing state." }
```

## Endpoint catalog

| API | Method and route | Request | Success | Main failure responses |
| --- | --- | --- | --- | --- |
| API-01 | GET /api/v1/equipment | Optional available=true or false | 200 equipment array | 400 invalid/unsupported query; 500 |
| API-02 | GET /api/v1/students | Optional search | 200 student array | 400 invalid/unsupported query; 500 |
| API-03 | GET /api/v1/students/{id} | None | 200 student | 400 invalid ID; 404 missing; 500 |
| API-04 | POST /api/v1/students | Student fields | 201 student and Location | 400 invalid fields; 409 duplicate number; 500 |
| API-05 | PUT /api/v1/students/{id} | Complete editable student fields | 200 student | 400 invalid fields/ID; 404 missing; 409 duplicate; 500 |
| API-06 | PATCH /api/v1/students/{id}/eligibility | isEligible | 200 student | 400 invalid body/ID; 404 missing; 500 |
| API-07 | GET /api/v1/equipment/{id} | None | 200 equipment | 400 invalid ID; 404 missing; 500 |
| API-08 | POST /api/v1/equipment | Equipment fields | 201 equipment and Location | 400 invalid fields; 409 duplicate code; 500 |
| API-09 | PUT /api/v1/equipment/{id} | Complete editable equipment fields | 200 equipment | 400 invalid/protected field or ID; 404 missing; 409 duplicate; 500 |
| API-10 | POST /api/v1/borrowings | One student, item, due date | 201 borrowing and Location | 400 invalid input/date; 404 missing reference; 409 business conflict; 500 |
| API-11 | POST /api/v1/checkout-requests | Student, at least two equipment IDs, due date | 201 { borrowings: [...] } | 400 invalid/duplicate/fewer than two; 404 missing reference; 409 conflict; 500 |
| API-12 | POST /api/v1/borrowings/{id}/return | Empty JSON object | 200 returned borrowing | 400 invalid ID/body; 404 missing; 409 already returned; 500 |
| API-13 | GET /api/v1/borrowings/{id} | None | 200 borrowing | 400 invalid ID; 404 missing; 500 |
| API-14 | GET /api/v1/borrowings | Search, status, sort, direction | 200 matching borrowing array | 400 unsupported query; 500 |
| API-15 | GET /api/v1/students/{id}/borrowings | None | 200 complete history array | 400 invalid ID; 404 missing student; 500 |
| API-16 | GET /api/v1/equipment/{id}/borrowings | None | 200 complete history array | 400 invalid ID; 404 missing equipment; 500 |

Wrong HTTP methods return 405 with the same safe error shape. Unknown routes return 404. Lists return [] when there are no matches.

## Student endpoints

### API-01 — list equipment

GET /api/v1/equipment

The optional available query accepts true or false. Omitting it returns all equipment.

Example: GET /api/v1/equipment?available=true

### API-02 — search students

GET /api/v1/students

The optional search value is trimmed and matches student name or student number case-insensitively and partially. Unsupported or repeated query parameters return 400.

Example: GET /api/v1/students?search=ada

### API-03 — retrieve one student

GET /api/v1/students/{id}

A valid but missing ID returns 404. An ID that is not a positive string ID returned by the API returns 400.

### API-04 — create a student

POST /api/v1/students

```json
{ "studentNumber": "ST-500", "fullName": "Rae Tan", "contact": null }
```

Returns 201, a student response, and a Location header for API-03. Student number and full name are required and nonblank. Comparison is case-insensitive after trimming. Duplicate numbers return 409. A supplied whitespace-only contact is invalid; omitted, null, or empty optional contact is stored as absent.

### API-05 — update a student

PUT /api/v1/students/{id}

```json
{ "studentNumber": "ST-500", "fullName": "Rae Tan", "contact": "rae@example.edu" }
```

Sends the complete editable field set. The existing student ID, eligibility, and borrowing history remain. Null contact clears it.

### API-06 — change borrowing eligibility

PATCH /api/v1/students/{id}/eligibility

```json
{ "isEligible": false }
```

Returns the updated student. Sending the existing eligibility value is a no-op and returns 200. Eligibility affects new checkouts; it does not prevent returns.

## Equipment endpoints

### API-07 — retrieve equipment

GET /api/v1/equipment/{id}

Returns the equipment response or 404.

### API-08 — register equipment

POST /api/v1/equipment

```json
{ "equipmentCode": "EQ-008", "name": "Tripod", "description": null }
```

Returns 201, an equipment response, and a Location header for API-07. Equipment code and name are required. Duplicate codes return 409. New equipment is available.

### API-09 — update equipment

PUT /api/v1/equipment/{id}

```json
{ "equipmentCode": "EQ-008", "name": "Camera Tripod", "description": "Portable tripod" }
```

Sends the complete editable field set. Availability and history remain server-owned. Supplying isAvailable or another unsupported property returns 400. Null description clears it.

## Borrowing endpoints

### API-10 — borrow one item

POST /api/v1/borrowings

```json
{ "studentId": "4", "equipmentId": "102", "expectedReturnDate": "2026-12-01" }
```

The date must be later than the server's local checkout date. The server assigns borrowedDate, borrowing ID, status, and returnedDate. The API rechecks eligibility, active borrowing limit, and equipment availability. Missing references return 404; eligibility, limit, and availability conflicts return 409. Success returns 201 and a Location header for API-13.

### API-11 — checkout multiple items atomically

POST /api/v1/checkout-requests

```json
{
  "studentId": "4",
  "equipmentIds": ["102", "106"],
  "expectedReturnDate": "2026-12-01"
}
```

At least two distinct IDs are required. The API validates the request, then revalidates the student and every item in one database transaction, checks the current limit and eligibility, and commits all borrowing rows and availability changes together. A known failure leaves no partial checkout. If the commit response is lost and the database state cannot be confirmed, the API returns an outcome_unknown error; clients must refresh before retrying.

### API-12 — return a borrowing

POST /api/v1/borrowings/{id}/return

Request body: {}

Only an active borrowing can be returned. The server determines the return date and restores equipment availability in the same transaction. A repeated return returns 409.

### API-13 — retrieve a borrowing

GET /api/v1/borrowings/{id}

Returns a borrowing including related student and equipment identifiers and display values.

### API-14 — search and sort borrowings

GET /api/v1/borrowings

Supported query values:

- search: trimmed, case-insensitive partial match on student full name, student number, or equipment name
- status: Active, Returned, or All; default All
- sort: borrowedDate or expectedReturnDate; default borrowedDate
- direction: asc or desc; default asc

Filters combine. Borrowing ID is the stable date-sort tie-breaker. Unknown or repeated query parameters and unsupported values return 400. Empty results return [].

Example: GET /api/v1/borrowings?search=ada&status=Returned&sort=expectedReturnDate&direction=desc

### API-15 — student borrowing history

GET /api/v1/students/{id}/borrowings

Returns all active and returned history for an existing student. An existing student with no history receives [].

### API-16 — equipment borrowing history

GET /api/v1/equipment/{id}/borrowings

Returns all active and returned history for an existing equipment item. An existing item with no history receives [].

## Error and status behavior

- 200: successful read, update, or return
- 201: successful create
- 400: invalid JSON, syntax, required field, ID, or query
- 404: missing resource or route
- 405: unsupported method
- 409: duplicate identifier or business-rule conflict
- 500: unexpected database/server failure or unknown operation outcome

A 500 is a received HTTP response; an unreachable API produces no HTTP response. Error bodies do not expose credentials, connection strings, or stack traces.

