# Lab 5 Initial Project Audit

Audit date: 2026-11-29 (Asia/Manila)

## Sources and scope

The pasted request is the user's instruction to continue this repository, audit it before major changes, implement the Lab 5 upgrade, and keep Git changes under the stated approval limits. The two supplied PDFs are the instructor's assignment and acceptance reference. They define the `/api/v1` contract, OpenAPI requirement, controlled test data, T01-T08 procedures, evidence expectations, and submission rubric. The API reference also points to the official Lab 4 use-case suite; that linked source was not accessible during this audit. The local Activity 4 use-case suite was inspected but should be reconciled with the official suite if the instructor's copy differs.

No application code was changed before completing this audit. This file records the Phase 1 result.

## Repository and technology

`EquipmentBorrowing.slnx` currently contains six .NET 10 projects: Domain, Application, Infrastructure, Avalonia Desktop, Demo, and Tests. There is no ASP.NET Core API project. The installed SDK is .NET 10.0.401. Existing dependencies include EF Core 10.0.12, Npgsql EF Core 10.0.3, Avalonia 12.1.1, CommunityToolkit.Mvvm 8.4.2, and xUnit.

The code is layered: application services depend on repository interfaces; EF repositories in Infrastructure use `IDbContextFactory<EquipmentBorrowingDbContext>`. The current composition root is `EquipmentBorrowing.Desktop/App.axaml.cs`, which registers the PostgreSQL context factory, EF repositories, and application services inside Avalonia. The desktop project references Infrastructure directly. There is no HTTP client, API host, published JSON DTO contract, or OpenAPI document. Therefore the current desktop-to-database boundary does not meet the Lab 5 architecture.

## Existing behavior and data rules

The domain already models student numbers, normalized identifiers, names, contact information, eligibility, equipment codes/descriptions/availability, borrowing status, return dates, and multi-item checkout batch IDs. The existing rules include a three-item active borrowing limit, case-insensitive normalized uniqueness for student and equipment identifiers, eligibility and availability checks, local-calendar due dates, retained return history, and server-generated checkout/return dates.

The existing PostgreSQL repository implements transactional checkout and return paths, locks records for revalidation, and has explicit not-committed/unknown-outcome exceptions. PostgreSQL mappings include foreign keys, uniqueness and date/status checks, and a filtered unique index allowing at most one active borrowing per equipment item. These paths should be reused behind the API and regression-checked rather than replaced casually.

`EquipmentBorrowing.Infrastructure/Persistence/Migrations` contains legacy SQLite migrations and a separate PostgreSQL initial migration under `PostgreSql`; the project file excludes the legacy migration sources from the active assembly. The database initializer applies migrations and seeds sample rows only when all three tables are empty. That seed is not the instructor's controlled S1-S4/E1-E7 dataset. No live PostgreSQL connection was configured for this audit, so current database contents and migration state could not be inspected.

The Avalonia UI has Equipment, Students, Checkout & Returns, and Histories & Search tabs, with existing workflows implemented through application services. It currently talks directly to those services and PostgreSQL; it does not send HTTP requests or distinguish an unreachable API from a received HTTP 500.

## Verification and documentation baseline

The test project contains workflow tests, an isolated SQLite persistence test, and PostgreSQL integration tests. The PostgreSQL tests require `EQUIPMENT_BORROWING_TEST_CONNECTION_STRING` and are skipped when it is absent. No such test connection was configured during the audit. Existing `docs/verification-report.md` records earlier Activity 4 checks; those records are not evidence for Lab 5 HTTP behavior. No Lab 5 endpoint acceptance test has been run in this audit.

The repository has an Activity 4 use-case suite, traceability matrix, and acceptance evidence. The root README describes the existing PostgreSQL desktop setup. The required Lab 5 endpoint reference, OpenAPI description, baseline record, architecture explanation, T01-T08 evidence record, and Lab 5 traceability are not yet present. The old Activity 4 reports also contain historical environment and Git statements and should not be reused as current Lab 5 results.

## Git continuity and worktree state

The current branch is `main`; `HEAD` is `44c7e0a` (`Update`) and its parent is `0d221890908526e4853ff6f8fd1ab5bb688946de` (`Final_Lab_Act_4`). The parent is a plausible Lab 4 baseline candidate, but the repository alone does not prove that this was the version submitted to the instructor. No Git tags currently exist.

At audit time, source and documentation files had no pre-existing local edits. The worktree did contain numerous modified or untracked Visual Studio and generated `bin`/`obj` artifacts; these are preserved. Generated build artifacts are tracked in Git, and the repository has no `.gitignore`, so builds can leave noisy worktree changes. No branch, commit, tag, or remote was changed for this audit.

## Main Lab 5 gaps and implementation order

1. Add an independently runnable ASP.NET Core API host, versioned DTOs, all 16 endpoints, safe status/error mapping, and machine-readable OpenAPI.
2. Move application-service, repository, and EF/PostgreSQL registration to the API host. Replace desktop database wiring with an asynchronous HTTP client and UI feedback that distinguishes no response, HTTP errors, and unknown mutation outcomes.
3. Preserve the existing domain, PostgreSQL migrations, history, transaction logic, and business constraints. Add only schema changes proven necessary by the API contract.
4. Document repeatable local setup and provide a safe way to prepare the instructor's controlled dataset in a disposable database; do not reset a user's ordinary database.
5. Run the available build/tests and execute T01-T08 only where the required API, disposable PostgreSQL database, and UI environment are available. Record unrun tests and missing evidence honestly.
6. Replace or supplement the Activity 4 documentation with the required Lab 5 endpoint reference, baseline record, architecture explanation, traceability matrix, and consolidated test evidence.

The official Lab 5 reference requires a `lab5-submitted` tag on the completed revision. The user's pasted instruction also forbids automatic commits and remote changes without approval. A submission tag cannot accurately identify uncommitted work, so Git publication remains a final, separately reviewable step after implementation and verification.
