# Implementation Baseline Record

## Student identification

Submitted by: Ted Emmanuel M. Balaba  
Student ID: 2024301390

## Lab 4 baseline

- Current branch before Lab 5 work: main
- Repository HEAD before Lab 5 work: 44c7e0a69451a82615a2a8543ece67f1d167de38
- Parent candidate: 0d221890908526e4853ff6f8fd1ab5bb688946de, commit subject Final_Lab_Act_4
- Identification basis: local Git history and the parent commit subject.
- Authentic submission status: the local history is verifiable, but the repository alone does not prove that the parent candidate is the exact version submitted to the instructor. No official submission receipt or original exported snapshot was available during implementation.

The Lab 4 project included Avalonia Desktop, Domain, Application, Infrastructure, Demo, and Tests. Desktop composed EF Core/Npgsql repositories and application services directly. PostgreSQL migrations and multi-item transaction logic were already present.

## Lab 5 changes

- Added EquipmentBorrowing.Api as the independently runnable ASP.NET Core host.
- Added EquipmentBorrowing.Contracts as the shared JSON contract.
- Added all API-01 through API-16 routes under /api/v1 and runtime OpenAPI at /openapi/v1.json.
- Moved database and service composition to the API host.
- Replaced desktop database wiring with EquipmentBorrowingApiClient and Api:BaseUrl configuration.
- Added safe HTTP error mapping, query/body validation, focused HTTP contract tests, controlled acceptance data, and a test-only PostgreSQL fault trigger.
- Kept the existing Domain/Application/Infrastructure boundaries, database relationships, and borrowing rules.

## Before and after boundary

Before: Avalonia ViewModels called Application services directly; the Desktop composition root registered DbContextFactory, EF repositories, and DatabaseInitializer.

After: Avalonia calls the API asynchronously over JSON. The API composes Application services, repository abstractions, EF Core/Npgsql, and PostgreSQL.

## Database and relationship changes

No entity schema change was required for the published Lab 5 contract. The existing PostgreSQL initial migration and model snapshot remain in place. Older SQLite migration sources remain preserved and excluded from the active PostgreSQL migration assembly. The API applies the existing PostgreSQL migration. No automatic SQLite data copy or destructive migration was introduced.

StudentId and EquipmentId foreign keys remain the stable relationships in Borrowings. API IDs are string representations of those database keys; student numbers and equipment codes remain separate display/lookup values.

## Earlier revision status at the time of this record

This section is a point-in-time note from the earlier API implementation. At that time, the work was still uncommitted and no final revision marker had been created. It does not describe the current repository state. The authentic baseline and verified release reference are recorded in [release-and-baseline.md](release-and-baseline.md). No `lab5-submitted` tag has been fabricated.

## Reproduction and evidence

See [README.md](../README.md) for API and desktop commands, PostgreSQL setup, migrations, database base URL configuration, test data reset, and fault injection. [TEST_EXECUTION_AND_EVIDENCE.md](TEST_EXECUTION_AND_EVIDENCE.md) and the [API probe archive](evidence/api-probes/README.md) preserve earlier execution evidence and its limits.

