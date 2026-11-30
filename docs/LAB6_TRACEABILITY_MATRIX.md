# Lab 6 Cross-Laboratory Traceability Matrix

- **Student:** Ted Emmanuel M. Balaba (2024301390)
- **Automated result:** 53 passed, 0 failed, 0 skipped on 2026-11-30.
- **TRX:** docs/evidence/lab6/test-results/lab6-full.trx.
- **Manual acceptance:** MA6-01 and MA6-02 passed; see docs/LAB6_MANUAL_ACCEPTANCE.md.

## Use case → rule → API → scenario → implementation → result

| Use case | Related business rules | API contracts | TC6 scenarios | Actual enabled test implementation | Result / evidence |
| --- | --- | --- | --- | --- | --- |
| UC-01 View Equipment Catalog | BR-05–07, BR-10, BR-19 | API-01 | U01, E07 | Lab6UseCaseApiTests.TC6_U01_catalog_returns_exact_fixture_and_empty_catalog; Lab6TransportAndPersistenceTests.TC6_E07a_client_reports_no_response_without_retrying | U01 Passed; E07a Passed. TRX |
| UC-02 Find Available Equipment | BR-10, BR-19 | API-01 | U02 | Lab6UseCaseApiTests.TC6_U02_available_filter_includes_only_available_fixture_items | Passed. TRX |
| UC-03 Borrow Equipment | BR-08–11, BR-14–16, BR-19 | API-10, API-13 | U03, E02, E03, E05, E07, E08 | Lab6UseCaseApiTests.TC6_U03_single_checkout_returns_location_and_persists_item; Lab6EdgeCaseApiTests.TC6_E02_limit_boundary_subcases_have_exact_counts_and_item_states; Lab6EdgeCaseApiTests.TC6_E03_protocol_errors_have_contract_statuses_and_leave_database_unchanged; Lab6EdgeCaseApiTests.TC6_E05_stale_and_concurrent_checkout_requests_cannot_create_conflicting_active_rows; Lab6TransportAndPersistenceTests.TC6_E07b_reachable_api_server_error_is_safe_and_has_no_partial_write; Lab6TransportAndPersistenceTests.TC6_E07c_committed_write_with_dropped_response_is_unknown_without_retry; Lab6TransportAndPersistenceTests.TC6_E08_data_survives_api_process_restart | All mapped scenarios Passed. TRX |
| UC-04 View Active Borrowings | BR-14, BR-19 | API-14 | U04, U09 | Lab6UseCaseApiTests.TC6_U04_active_borrowings_have_expected_members_and_exclude_returned_item; Lab6UseCaseApiTests.TC6_U09_search_filters_both_sorts_and_id_tiebreak_are_correct | Passed. TRX |
| UC-05 Return Equipment | BR-10, BR-13–14, BR-19 | API-12, API-13 | U05, U14, E08 | Lab6UseCaseApiTests.TC6_U05_return_keeps_identity_history_and_repeat_is_unchanged; Lab6UseCaseApiTests.TC6_U14_restriction_blocks_new_borrowing_but_allows_return_and_reenable; Lab6TransportAndPersistenceTests.TC6_E08_data_survives_api_process_restart | Passed. TRX |
| UC-06 Check Out Multiple Equipment Items | BR-08–12, BR-14–16, BR-19 | API-11 | U06, E02–E05, E07 | Lab6UseCaseApiTests.TC6_U06_multi_item_checkout_persists_both_items_atomically; Lab6EdgeCaseApiTests.TC6_E02_limit_boundary_subcases_have_exact_counts_and_item_states; Lab6EdgeCaseApiTests.TC6_E03_protocol_errors_have_contract_statuses_and_leave_database_unchanged; Lab6EdgeCaseApiTests.TC6_E04_http_batch_failure_after_insert_rolls_back_every_row_and_equipment_change; Lab6EdgeCaseApiTests.TC6_E05_stale_and_concurrent_checkout_requests_cannot_create_conflicting_active_rows; Lab6TransportAndPersistenceTests.TC6_E07b_reachable_api_server_error_is_safe_and_has_no_partial_write | Passed. TRX and fresh PostgreSQL readbacks |
| UC-07 View Student Borrowing History | BR-14, BR-19 | API-03, API-15 | U07 | Lab6UseCaseApiTests.TC6_U07_student_history_has_relationships_and_distinguishes_empty_from_missing | Passed. TRX |
| UC-08 View Equipment Borrowing History | BR-14, BR-19 | API-07, API-16 | U08, U16 | Lab6UseCaseApiTests.TC6_U08_equipment_history_has_relationships_and_distinguishes_empty_from_missing; Lab6UseCaseApiTests.TC6_U16_equipment_update_preserves_availability_identity_and_history | Passed. TRX |
| UC-09 Search, Filter, and Sort Borrowings | BR-17, BR-19 | API-14 | U09, E03 | Lab6UseCaseApiTests.TC6_U09_search_filters_both_sorts_and_id_tiebreak_are_correct; Lab6EdgeCaseApiTests.TC6_E03_protocol_errors_have_contract_statuses_and_leave_database_unchanged | Passed. TRX |
| UC-12 Register Student | BR-01–02, BR-16, BR-19 | API-03, API-04 | U12, E01, E08 | Lab6UseCaseApiTests.TC6_U12_student_registration_returns_default_location_and_durable_row; Lab6EdgeCaseApiTests.TC6_E01_normalized_duplicates_are_rejected_by_http_and_database; Lab6TransportAndPersistenceTests.TC6_E08_data_survives_api_process_restart | Passed. TRX |
| UC-13 Update Student Information | BR-01–03, BR-14, BR-16, BR-19 | API-02, API-03, API-05, API-15 | U13, E01, E06 | Lab6UseCaseApiTests.TC6_U13_student_search_and_update_preserve_identity_and_history; Lab6EdgeCaseApiTests.TC6_E01_normalized_duplicates_are_rejected_by_http_and_database; Lab6EdgeCaseApiTests.TC6_E06_optional_and_protected_fields_have_expected_responses_and_persisted_state | Passed. TRX |
| UC-14 Change Student Eligibility | BR-04, BR-08, BR-13–14, BR-19 | API-06, API-10, API-12 | U14 | Lab6UseCaseApiTests.TC6_U14_restriction_blocks_new_borrowing_but_allows_return_and_reenable | Passed. TRX |
| UC-15 Register Equipment | BR-05–06, BR-10, BR-16, BR-19 | API-07, API-08 | U15, E01, E08 | Lab6UseCaseApiTests.TC6_U15_equipment_registration_returns_default_and_rejects_duplicate; Lab6EdgeCaseApiTests.TC6_E01_normalized_duplicates_are_rejected_by_http_and_database; Lab6TransportAndPersistenceTests.TC6_E08_data_survives_api_process_restart | Passed. TRX |
| UC-16 Update Equipment Information | BR-05–07, BR-10, BR-14, BR-16, BR-19 | API-07, API-09, API-16 | U16, E01, E06 | Lab6UseCaseApiTests.TC6_U16_equipment_update_preserves_availability_identity_and_history; Lab6EdgeCaseApiTests.TC6_E01_normalized_duplicates_are_rejected_by_http_and_database; Lab6EdgeCaseApiTests.TC6_E06_optional_and_protected_fields_have_expected_responses_and_persisted_state | Passed. TRX |

## API contract → real HTTP test

Every route below was exercised by the actual ASP.NET Core pipeline; PostgreSQL-backed Lab 6 cases use PostgreSQL for fixture and state assertions. ApiEndpointTests also retrieves the generated OpenAPI document and checks the complete operation set.

| API | Route/operation | Actual HTTP test |
| --- | --- | --- |
| API-01 | GET /api/v1/equipment | TC6-U01, TC6-U02, TC6-U16 |
| API-02 | GET /api/v1/students | TC6-U13 |
| API-03 | GET /api/v1/students/{id} | TC6-U13; TC6-E03 missing resource |
| API-04 | POST /api/v1/students | TC6-U12; TC6-E01 duplicate |
| API-05 | PUT /api/v1/students/{id} | TC6-U13; TC6-E06 |
| API-06 | PATCH /api/v1/students/{id}/eligibility | TC6-U14 |
| API-07 | GET /api/v1/equipment/{id} | TC6-U16 |
| API-08 | POST /api/v1/equipment | TC6-U15; TC6-E01 duplicate |
| API-09 | PUT /api/v1/equipment/{id} | TC6-U16; TC6-E06 |
| API-10 | POST /api/v1/borrowings | TC6-U03; TC6-E02, E03, E05, E08 |
| API-11 | POST /api/v1/checkout-requests | TC6-U06; TC6-E02, E03, E04, E05, E07b |
| API-12 | POST /api/v1/borrowings/{id}/return | TC6-U05, TC6-U14 |
| API-13 | GET /api/v1/borrowings/{id} | TC6-U03, TC6-U05 |
| API-14 | GET /api/v1/borrowings | TC6-U04, TC6-U09; TC6-E03 invalid query/protocol behavior |
| API-15 | GET /api/v1/students/{id}/borrowings | TC6-U07, TC6-U13 |
| API-16 | GET /api/v1/equipment/{id}/borrowings | TC6-U08, TC6-U16 |

## Manual acceptance

MA6-01 and MA6-02 are not inferred from automated coverage or source inspection. Both have recorded human observations, with the independent HTTP and PostgreSQL evidence linked in docs/LAB6_MANUAL_ACCEPTANCE.md.
