# Lab 6 Evidence Index

| Artifact | What it supports | Limit |
| --- | --- | --- |
| test-results/lab6-full.trx | Final full regression result: 53 passed, 0 failed, 0 skipped. | Test output alone does not replace inspection of enabled assertions or state checks; source methods are named in docs/LAB6_TEST_EXECUTION_RECORD.md. |
| openapi-v1.json | Runtime OpenAPI 3.1.1 capture from the independent API process. | The JSON describes the published contract; the test suite separately exercises routes over HTTP. |
| ma6-02-api-independent-read.md | Direct GET/POST results and fresh PostgreSQL readback from the standalone API process. | The human desktop refresh confirmation is recorded in docs/LAB6_MANUAL_ACCEPTANCE.md. |
| ma6-02-independent-write.json | HTTP 201 body for the independently created test equipment record. | It proves the API response, not that the desktop refreshed. |
| ma6-01-post-stop-db-read.md | Fresh psql snapshot while the API process was stopped. | It does not substitute for the human observation of the unreachable message. |
| fixture-reset-readback.md | Readback after the reproducible fixed-date fixture reset script ran. | Applies only to the disposable test database. |

No UI screenshots are included. MA6-01 explicitly requires no UI automation; the completed human observations are recorded in docs/LAB6_MANUAL_ACCEPTANCE.md.
