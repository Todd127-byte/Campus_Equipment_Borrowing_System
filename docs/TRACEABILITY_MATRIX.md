# Lab 5 Traceability Matrix

Statuses describe this environment's actual evidence as of 2026-11-29. The six API endpoint tests use in-memory repositories. They are not PostgreSQL persistence or acceptance-test evidence. T01-T08 are marked Not Run when their standardized procedure could not be completed.

## Use cases

| Lab 4 use case | Lab 5 endpoint(s) | Implementation references | Evidence reference | T status |
| --- | --- | --- | --- | --- |
| UC-01 View Equipment Catalog | API-01 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#GetEquipmentAsync; EquipmentBorrowing.Desktop/ViewModels/MainViewModel.cs#LoadCollectionsAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Equipment_routes_reject_protected_availability_and_report_duplicates; docs/evidence/api-probes/api-probe-results.md | T01/T07 Not Run |
| UC-02 Find Available Equipment | API-01 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#GetEquipmentAsync; EquipmentBorrowing.Desktop/Services/EquipmentBorrowingApiClient.cs#GetEquipmentAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Equipment_routes_reject_protected_availability_and_report_duplicates | T01/T07 Not Run |
| UC-03 Borrow Equipment | API-10, API-13 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#CreateBorrowingAsync/GetBorrowingAsync; EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowEquipmentAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates | T04/T07 Not Run |
| UC-04 View Active Borrowings | API-14 status=Active | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#SearchBorrowingsAsync; EquipmentBorrowing.Desktop/ViewModels/MainViewModel.cs#LoadCollectionsAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates | T01/T07 Not Run |
| UC-05 Return Equipment | API-12, API-13 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#ReturnBorrowingAsync; EquipmentBorrowing.Application/Services/ReturnEquipmentService.cs#ReturnEquipmentAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#ReturnAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates | T04/T07 Not Run |
| UC-06 Check Out Multiple Equipment Items | API-11 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#CreateCheckoutAsync; EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowMultipleEquipmentAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Multi_item_checkout_validates_references_availability_and_borrowing_limit | T05/T07 Not Run |
| UC-07 View Student Borrowing History | API-02, API-03, API-15 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#GetStudentHistoryAsync; EquipmentBorrowing.Application/Services/BrowseBorrowingsService.cs#GetStudentHistoryAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates | T01/T06 Not Run |
| UC-08 View Equipment Borrowing History | API-01, API-07, API-16 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#GetEquipmentHistoryAsync; EquipmentBorrowing.Application/Services/BrowseBorrowingsService.cs#GetEquipmentHistoryAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates | T01/T06 Not Run |
| UC-09 Search, Filter, and Sort | API-14 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#SearchBorrowingsAsync; EquipmentBorrowing.Application/Services/BrowseBorrowingsService.cs#SearchAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#GetRecordsAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Single_checkout_return_and_history_use_server_owned_dates; EquipmentBorrowing.Tests/BorrowingWorkflowTests.cs | T06/T07 Not Run |
| UC-12 Register Student | API-04 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#CreateStudentAsync; EquipmentBorrowing.Application/Services/ManageStudentsService.cs#RegisterAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Student_routes_validate_search_registration_updates_and_eligibility | T02/T07 Not Run |
| UC-13 Update Student Information | API-02, API-03, API-05 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#UpdateStudentAsync; EquipmentBorrowing.Application/Services/ManageStudentsService.cs#UpdateAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Student_routes_validate_search_registration_updates_and_eligibility | T02/T07 Not Run |
| UC-14 Change Student Eligibility | API-06 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#UpdateEligibilityAsync; EquipmentBorrowing.Application/Services/ManageStudentsService.cs#SetEligibilityAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Student_routes_validate_search_registration_updates_and_eligibility | T02/T07 Not Run |
| UC-15 Register Equipment | API-08 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#CreateEquipmentAsync; EquipmentBorrowing.Application/Services/ManageEquipmentService.cs#RegisterAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Equipment_routes_reject_protected_availability_and_report_duplicates | T03/T07 Not Run |
| UC-16 Update Equipment Information | API-01, API-07, API-09 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#UpdateEquipmentAsync; EquipmentBorrowing.Application/Services/ManageEquipmentService.cs#UpdateAsync | EquipmentBorrowing.Tests/ApiEndpointTests.cs#Equipment_routes_reject_protected_availability_and_report_duplicates | T03/T07 Not Run |

## Business rules

| Rule | Requirement preserved | Implementation references |
| --- | --- | --- |
| BR-01 | Student numbers are unique after trim/case normalization. | EquipmentBorrowing.Application/Services/ManageStudentsService.cs#RegisterAsync; EquipmentBorrowing.Infrastructure/Persistence/Configurations/StudentConfiguration.cs#Configure; EquipmentBorrowing.Infrastructure/Repositories/EfStudentRepository.cs |
| BR-02 | Student number and full name are required; contact is optional and whitespace-only supplied registration contact is rejected. | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#CreateStudentAsync; EquipmentBorrowing.Application/Services/ManageStudentsService.cs#RegisterAsync; EquipmentBorrowing.Infrastructure/Persistence/Configurations/StudentConfiguration.cs#Configure |
| BR-03 | Student edits keep the stable ID and existing borrowing links. | EquipmentBorrowing.Application/Services/ManageStudentsService.cs#UpdateAsync; EquipmentBorrowing.Infrastructure/Repositories/EfStudentRepository.cs#UpdateAsync; EquipmentBorrowing.Infrastructure/Persistence/Configurations/BorrowingConfiguration.cs#Configure (restricted foreign key) |
| BR-04 | Ineligible students cannot start new checkouts but can return existing items; setting the same value is a no-op. | EquipmentBorrowing.Application/Services/ManageStudentsService.cs#SetEligibilityAsync; EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowEquipmentAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync |
| BR-05 | Equipment codes are unique after normalization. | EquipmentBorrowing.Application/Services/ManageEquipmentService.cs#RegisterAsync; EquipmentBorrowing.Infrastructure/Persistence/Configurations/EquipmentConfiguration.cs#Configure; EquipmentBorrowing.Infrastructure/Repositories/EfEquipmentRepository.cs |
| BR-06 | Equipment code and name are required; new equipment starts available. | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#CreateEquipmentAsync; EquipmentBorrowing.Application/Services/ManageEquipmentService.cs#RegisterAsync; EquipmentBorrowing.Domain/Equipment.cs#Equipment |
| BR-07 | Clients cannot edit equipment availability. | EquipmentBorrowing.Contracts/EquipmentContracts.cs#UpdateEquipmentRequest; EquipmentBorrowing.Api/Infrastructure/ApiRequest.cs#ReadJsonAsync (rejects unmapped members); EquipmentBorrowing.Infrastructure/Repositories/EfEquipmentRepository.cs#UpdateAsync |
| BR-08 | Checkout requires an existing eligible student and existing available equipment. | EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowEquipmentAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync |
| BR-09 | A student can have at most three active borrowings. | EquipmentBorrowing.Domain/BorrowingRules.cs#MaximumActiveBorrowings; student row lock and count in EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync |
| BR-10 | Equipment already borrowed cannot be checked out again. | EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync; EquipmentBorrowing.Infrastructure/Persistence/Configurations/BorrowingConfiguration.cs#Configure (active-item unique index) |
| BR-11 | Expected return date must be later than local checkout date. | EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowEquipmentAsync; EquipmentBorrowing.Domain/BorrowingRules.cs#IsExpectedReturnDateValid; EquipmentBorrowing.Infrastructure/Persistence/Configurations/BorrowingConfiguration.cs#Configure (date check constraint) |
| BR-12 | Multi-item checkout requires at least two distinct items. | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#CreateCheckoutAsync; EquipmentBorrowing.Application/Services/BorrowEquipmentService.cs#BorrowMultipleEquipmentAsync |
| BR-13 | Only an active borrowing can be returned. | EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#ReturnAsync; EquipmentBorrowing.Domain/Borrowing.cs#MarkAsReturned |
| BR-14 | Borrowing history and student/equipment relationships remain available. | EquipmentBorrowing.Infrastructure/Persistence/Configurations/BorrowingConfiguration.cs#Configure; EquipmentBorrowing.Application/Services/BrowseBorrowingsService.cs#GetStudentHistoryAsync/GetEquipmentHistoryAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#GetStudentHistoryAsync/GetEquipmentHistoryAsync |
| BR-15 | Multi-item checkout revalidates and commits all items atomically. | EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#CreateCheckoutAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#LockStudentAsync/LockEquipmentAsync |
| BR-16 | PostgreSQL constraints protect uniqueness, dates, status, and relationships. | EquipmentBorrowing.Infrastructure/Persistence/Configurations/StudentConfiguration.cs; EquipmentBorrowing.Infrastructure/Persistence/Configurations/EquipmentConfiguration.cs; EquipmentBorrowing.Infrastructure/Persistence/Configurations/BorrowingConfiguration.cs; EquipmentBorrowing.Infrastructure/Persistence/Migrations/PostgreSql/20261120120247_InitialPostgreSql.cs |
| BR-17 | Search, filters, sort direction, and stable ID tie-break combine correctly. | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#SearchBorrowingsAsync; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#GetRecordsAsync |
| BR-18 | Known failures roll back; unknown commit outcomes are not misreported or retried. | EquipmentBorrowing.Application/Exceptions/OperationNotCommittedException.cs; EquipmentBorrowing.Application/Exceptions/OperationOutcomeUnknownException.cs; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs#InspectCheckoutOutcomeAsync; EquipmentBorrowing.Desktop/Services/ApiOutcomeUnknownException.cs#ApiOutcomeUnknownException |
| BR-19 | Persistence and async refresh survive the application boundary. | EquipmentBorrowing.Desktop/Services/EquipmentBorrowingApiClient.cs; EquipmentBorrowing.Desktop/ViewModels/MainViewModel.cs; EquipmentBorrowing.Infrastructure/Repositories/EfBorrowingRepository.cs; PostgreSQL integration tests (skipped in current environment) |

## API endpoint implementation map

| API | Handler |
| --- | --- |
| API-01 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#GetEquipmentAsync |
| API-02 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#GetStudentsAsync |
| API-03 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#GetStudentAsync |
| API-04 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#CreateStudentAsync |
| API-05 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#UpdateStudentAsync |
| API-06 | EquipmentBorrowing.Api/Endpoints/StudentsEndpoints.cs#UpdateEligibilityAsync |
| API-07 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#GetEquipmentByIdAsync |
| API-08 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#CreateEquipmentAsync |
| API-09 | EquipmentBorrowing.Api/Endpoints/EquipmentEndpoints.cs#UpdateEquipmentAsync |
| API-10 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#CreateBorrowingAsync |
| API-11 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#CreateCheckoutAsync |
| API-12 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#ReturnBorrowingAsync |
| API-13 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#GetBorrowingAsync |
| API-14 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#SearchBorrowingsAsync |
| API-15 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#GetStudentHistoryAsync |
| API-16 | EquipmentBorrowing.Api/Endpoints/BorrowingsEndpoints.cs#GetEquipmentHistoryAsync |

## Acceptance tests and current evidence

| Test | Source and expected scope | Actual evidence | Formal status |
| --- | --- | --- | --- |
| T01 | API-01-03,07,13-16 reads, OpenAPI, missing/empty behavior | OpenAPI and error-route probe; no controlled PostgreSQL reads | Not Run |
| T02 | API-04-06 student data, uniqueness, eligibility, history | In-memory HTTP contract test; no PostgreSQL state/restart readback | Not Run |
| T03 | API-07-09 equipment create/edit/uniqueness/protected fields | In-memory HTTP contract test; no PostgreSQL state/restart readback | Not Run |
| T04 | API-10,12-13 single checkout, return, persistence | In-memory HTTP contract test only | Not Run |
| T05 | API-10-11 limit boundaries and atomic rollback | In-memory validations; PostgreSQL fault trigger not installed/run | Not Run |
| T06 | API-14-16 search, filters, sorting, histories | In-memory HTTP search/history test and workflow tests; no controlled PostgreSQL run | Not Run |
| T07 | Desktop HTTP-only behavior, API independence, responsive refresh | Build and source-reference inspection only; no interactive desktop walk or screenshot | Not Run |
| T08 | No-response versus 500, recovery, persistence after restart | Live API safe 500 probe with unavailable test database; desktop unreachable/recovery/restart not run | Not Run |

