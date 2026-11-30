# Lab 6 Test Execution Record

- **Student:** Ted Emmanuel M. Balaba
- **Student ID:** 2024301390
- **Execution date:** 2026-11-30 (Asia/Manila)
- **Repository baseline:** 5a405d12423f4bd5006a4e7586501c80dc63f0a8
- **Runtime:** .NET SDK 10; Windows; PostgreSQL 18 isolated test cluster on loopback.

## Automated regression run

Command:

~~~powershell
$env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING = "Host=127.0.0.1;Port=55432;Database=equipment_borrowing_test;Username=lab6_test;Pooling=false"
dotnet test EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj --no-restore --logger "trx;LogFileName=lab6-full.trx" --logger "console;verbosity=minimal" --results-directory docs/evidence/lab6/test-results
~~~

- **Build:** dotnet build EquipmentBorrowing.slnx --no-restore succeeded with 0 warnings and 0 errors.
- **Observed tests:** Passed 53, failed 0, skipped 0. The recorded TRX is [lab6-full.trx](evidence/lab6/test-results/lab6-full.trx). PostgreSQL cases created a fresh random schema inside the dedicated _test database, applied the production migration, seeded the controlled fixture, verified state through new contexts, then dropped only that schema. TC6-E08 also launched, stopped, and relaunched the actual API assembly against the same schema.

## TC6 scenario results

| Case | Enabled xUnit implementation | Expected and observed result | Status | Evidence |
| --- | --- | --- | --- | --- |
| TC6-U01 | Lab6UseCaseApiTests.TC6_U01_catalog_returns_exact_fixture_and_empty_catalog | Exact fixture fields and empty catalog returned over HTTP. | Passed | TRX; source method |
| TC6-U02 | Lab6UseCaseApiTests.TC6_U02_available_filter_includes_only_available_fixture_items | Available filter returned only available fixture items. | Passed | TRX; source method |
| TC6-U03 | Lab6UseCaseApiTests.TC6_U03_single_checkout_returns_location_and_persists_item | 201 and Location; fresh PostgreSQL context showed one active row and the item unavailable. | Passed | TRX; source method |
| TC6-U04 | Lab6UseCaseApiTests.TC6_U04_active_borrowings_have_expected_members_and_exclude_returned_item | Active query contained only active fixture rows. | Passed | TRX; source method |
| TC6-U05 | Lab6UseCaseApiTests.TC6_U05_return_keeps_identity_history_and_repeat_is_unchanged | Return/history persisted; repeated return conflicted with state unchanged. | Passed | TRX; source method |
| TC6-U06 | Lab6UseCaseApiTests.TC6_U06_multi_item_checkout_persists_both_items_atomically | HTTP batch checkout persisted both borrowings and both item-state changes. | Passed | TRX; source method |
| TC6-U07 | Lab6UseCaseApiTests.TC6_U07_student_history_has_relationships_and_distinguishes_empty_from_missing | Student history retained related fields; empty and missing results differed correctly. | Passed | TRX; source method |
| TC6-U08 | Lab6UseCaseApiTests.TC6_U08_equipment_history_has_relationships_and_distinguishes_empty_from_missing | Equipment history retained related fields; empty and missing results differed correctly. | Passed | TRX; source method |
| TC6-U09 | Lab6UseCaseApiTests.TC6_U09_search_filters_both_sorts_and_id_tiebreak_are_correct | Search, statuses, both date sorts/directions, and ID tie-break matched expected order. | Passed | TRX; source method |
| TC6-U12 | Lab6UseCaseApiTests.TC6_U12_student_registration_returns_default_location_and_durable_row | Student create returned 201/Location/default eligibility and persisted. | Passed | TRX; source method |
| TC6-U13 | Lab6UseCaseApiTests.TC6_U13_student_search_and_update_preserve_identity_and_history | Search/edit retained database identity and borrowing relationships. | Passed | TRX; source method |
| TC6-U14 | Lab6UseCaseApiTests.TC6_U14_restriction_blocks_new_borrowing_but_allows_return_and_reenable | Restriction blocked new checkout while return and later re-enable succeeded. | Passed | TRX; source method |
| TC6-U15 | Lab6UseCaseApiTests.TC6_U15_equipment_registration_returns_default_and_rejects_duplicate | Equipment create returned 201/Location/available; duplicate was rejected. | Passed | TRX; source method |
| TC6-U16 | Lab6UseCaseApiTests.TC6_U16_equipment_update_preserves_availability_identity_and_history | Edit preserved stable ID, availability, and history. | Passed | TRX; source method |
| TC6-E01 | Lab6EdgeCaseApiTests.TC6_E01_normalized_duplicates_are_rejected_by_http_and_database | Normalized duplicate requests conflicted; direct PostgreSQL writes hit unique constraints. | Passed | TRX; SQLSTATE assertions |
| TC6-E02 | Lab6EdgeCaseApiTests.TC6_E02_limit_boundary_subcases_have_exact_counts_and_item_states | Single reaches limit; batch reaches exactly limit; over-limit batch writes nothing. | Passed | TRX; fresh PostgreSQL assertions |
| TC6-E03 | Lab6EdgeCaseApiTests.TC6_E03_protocol_errors_have_contract_statuses_and_leave_database_unchanged | Malformed/invalid/missing/unknown/wrong-method/conflict requests returned expected codes/statuses with unchanged counts. | Passed | TRX; HTTP response and count assertions |
| TC6-E04 | Lab6EdgeCaseApiTests.TC6_E04_http_batch_failure_after_insert_rolls_back_every_row_and_equipment_change | Trigger was reached after insert; response was safe 500; fresh reads showed no added rows or changed availability. | Passed | TRX; trigger sequence and readback |
| TC6-E05 | Lab6EdgeCaseApiTests.TC6_E05_stale_and_concurrent_checkout_requests_cannot_create_conflicting_active_rows | Stale API and direct duplicate writes were rejected; concurrent HTTP requests produced one 201 and one 409. | Passed | TRX; unique SQLSTATE and fresh readback |
| TC6-E06 | Lab6EdgeCaseApiTests.TC6_E06_optional_and_protected_fields_have_expected_responses_and_persisted_state | Optional nulls persisted; invalid/protected/duplicate changes returned 400/409 and left correct rows. | Passed | TRX; fresh PostgreSQL readback |
| TC6-E07a | Lab6TransportAndPersistenceTests.TC6_E07a_client_reports_no_response_without_retrying | Handler simulated a missing response; GET became a connection error, mutation an unknown outcome, one send each. | Passed | TRX; deterministic transport double |
| TC6-E07b | Lab6TransportAndPersistenceTests.TC6_E07b_reachable_api_server_error_is_safe_and_has_no_partial_write | Actual HTTP 500 was mapped as a received response; fault trigger and fresh PostgreSQL reads proved no partial write. | Passed | TRX; trigger sequence and readback |
| TC6-E07c | Lab6TransportAndPersistenceTests.TC6_E07c_committed_write_with_dropped_response_is_unknown_without_retry | Actual API committed; handler dropped its response; client reported unknown outcome and sent once; fresh read found the committed borrowing. | Passed | TRX; request count and fresh readback |
| TC6-E08 | Lab6TransportAndPersistenceTests.TC6_E08_data_survives_api_process_restart | Student, equipment, borrowing, and return remained readable after stopping and restarting a separate API process. | Passed | TRX; process harness and independent database context |

## Manual acceptance cases

| Case | Result | Record |
| --- | --- | --- |
| MA6-01 | Passed | Human observation confirmed responsive interaction during the delayed request, the loading/success messages, “Could not be reached” while the API was stopped, and recovery after restart. Fresh psql read while stopped showed unchanged fixture counts and availability. See [manual acceptance record](LAB6_MANUAL_ACCEPTANCE.md) and [database snapshot](evidence/lab6/ma6-01-post-stop-db-read.md). |
| MA6-02 | Passed | Standalone API returned 16-operation OpenAPI and fixture reads; independent POST returned 201; fresh PostgreSQL readback agreed; the student confirmed EQ-MA6-02 appeared after desktop refresh. See [manual acceptance record](LAB6_MANUAL_ACCEPTANCE.md) and [HTTP/database evidence](evidence/lab6/ma6-02-api-independent-read.md). |

## Evidence limits

- HTTP status assertions and PostgreSQL assertions in the automated tests use the real ASP.NET Core pipeline and PostgreSQL provider.
- TC6-E07a deliberately uses a transport double; it proves the desktop client's classification/no-retry behavior only, not API/database behavior.
- TC6-E07b and TC6-E07c use the real test API host and PostgreSQL transaction state.
- The automated TC6-E08 harness verifies a real API process restart; this is separate from WebApplicationFactory tests.
- Both manual acceptance cases passed with human observations, independent API requests, and fresh PostgreSQL state evidence.
