# Lab 5 Local HTTP Probe Record

Date: 2026-11-29 (Asia/Manila)  
API: http://127.0.0.1:5082  
Configuration: startup migration disabled; database endpoint deliberately set to an unused local port. No real database credentials were used. This probe did not write application data.

## Requests and observed results

| Request | Result | Response |
| --- | --- | --- |
| GET /openapi/v1.json | 200 | Runtime OpenAPI 3.1.1 document retrieved; 16 operations across 11 paths. Checked-in copy: docs/openapi-v1.json. |
| GET /api/v1/not-a-route | 404 | `{"code":"not_found","message":"The requested route or resource was not found."}` |
| PUT /api/v1/equipment | 405 | `{"code":"method_not_allowed","message":"This HTTP method is not supported for the requested route."}` |
| GET /api/v1/equipment?available=maybe | 400 | `{"code":"invalid_query","message":"The available query value must be true or false."}` |
| GET /api/v1/equipment?extra=value | 400 | `{"code":"invalid_query","message":"Unsupported query parameter 'extra'."}` |
| POST /api/v1/equipment with `isAvailable` in the body | 400 | `{"code":"invalid_json","message":"The request body is not valid JSON for this endpoint."}` |
| GET /api/v1/students | 500 | `{"code":"server_error","message":"The server could not complete the request. Try again after checking the service status."}` |

All error responses used `application/json; charset=utf-8`. The received 500 contained no connection string, password, or stack trace. Full captured status and response bodies are in `api-probe-results.json`.

This verifies HTTP error formatting and route behavior only. It is not evidence of PostgreSQL persistence, rollback, or failure recovery.
