# Verification Evidence

This folder contains the machine-readable results and supporting records for the completed application verification. The [test execution record](../test-execution-record.md) lists each required scenario, its assertions, its outcome, and its evidence.

| Evidence | Location | What it supports |
| --- | --- | --- |
| Full automated regression result | [full-regression.trx](test-results/full-regression.trx) | 53 passing tests, including real HTTP pipeline and isolated PostgreSQL scenarios. |
| Acceptance evidence index | [acceptance/](acceptance/README.md) | Runtime OpenAPI capture, independent API requests, database readbacks, and manual-check support. |
| Manual observations | [manual-acceptance.md](../manual-acceptance.md) | Human observations for responsiveness, API unavailability and recovery, and desktop refresh after an independent API write. |
| Earlier API probes | [api-probes/](api-probes/README.md) | Earlier route and OpenAPI captures retained as project history. |
| Earlier verification notes | [historical-verification-index.md](historical-verification-index.md) | Earlier implementation snapshots and their limits; these are not the current full-regression result. |

No UI screenshots are included. The desktop checks requiring human interaction are recorded from the student's observations; automated UI interaction was excluded by the acceptance procedure.
