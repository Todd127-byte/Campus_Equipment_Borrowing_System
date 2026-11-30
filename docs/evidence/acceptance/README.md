# Acceptance Evidence Index

| Artifact | What it supports | Limit |
| --- | --- | --- |
| Full regression result | [TRX output](../test-results/full-regression.trx) | Test output complements the enabled assertions and independent state checks listed in the [execution record](../../test-execution-record.md). |
| Runtime OpenAPI | [openapi-v1.json](openapi-v1.json) | Shows the standalone API document; automated tests separately exercise routes over HTTP. |
| Independent API read and database readback | [cross-client-refresh-read.md](cross-client-refresh-read.md) | The user's desktop refresh observation is in the [manual acceptance record](../../manual-acceptance.md). |
| Independent equipment write | [independent-api-equipment-write.json](independent-api-equipment-write.json) | Shows the HTTP 201 body; the desktop refresh is a separate human observation. |
| Database snapshot during API outage | [unavailable-api-database-read.md](unavailable-api-database-read.md) | Supports the fresh database state read; the unreachable message was observed by the user. |
| Fixture reset readback | [dataset-reset-readback.md](dataset-reset-readback.md) | Applies only to the disposable test database. |

No UI screenshots are included. MA6-01 explicitly requires human interaction instead of UI automation; the completed observations are in the [manual acceptance record](../../manual-acceptance.md).
