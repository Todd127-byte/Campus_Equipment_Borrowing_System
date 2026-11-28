# Lab 5 Evidence Folder

This directory is reserved for genuine T01-T08 evidence. Current state:

- api-probe-results.md records real local HTTP responses for OpenAPI, validation, route/method errors, and a safe database-error response.
- No PostgreSQL before/after query captures were available in the current environment.
- No desktop screenshots or interactive walkthrough captures were saved.
- The PostgreSQL T05 fault trigger was not installed or executed.

## Evidence to add after running against the disposable test database

- T01 actual request/response captures for equipment, students, specific IDs, histories, wrong route/method, and OpenAPI.
- T02/T03/T04 before/after PostgreSQL query results and process restart checks.
- T05 valid multi-item state, each invalid request result, trigger-induced 500, and fresh-connection proof that all rows and availability values rolled back.
- T06 request/response examples for all search fields, status, both sorts and directions, combined filters, empty results, and invalid values.
- T07 API-alone request, desktop workflow screenshots, independent API change followed by refresh, and project-reference walkthrough.
- T08 no-response capture with API stopped, distinct HTTP 500 with safe body, restored API/database, and fresh persisted-state reads after process restarts.

Redact passwords, connection strings, credentials, and unrelated student information. A screenshot alone is not evidence of persistence, transaction rollback, or desktop/API architecture.

