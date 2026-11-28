# Architecture Explanation

## Lab 4 boundary

Before this change, the Avalonia desktop application composed the application services, EF Core context factory, PostgreSQL repositories, and database initializer in EquipmentBorrowing.Desktop/App.axaml.cs. ViewModels called those application services directly. The repository also had Domain, Application, Infrastructure, Demo, and Tests projects.

The existing Application and Infrastructure code already contained the Lab 4 borrowing rules, PostgreSQL persistence, row locking, histories, and multi-item transaction logic. The Lab 5 work keeps those backend components and moves their composition behind the API.

## Lab 5 boundary

```mermaid
flowchart LR
    UI[Avalonia Views and ViewModels] -->|async JSON HTTP| Client[EquipmentBorrowingApiClient]
    Client -->|shared DTOs| API[ASP.NET Core API /api/v1]
    API --> App[Application services]
    App --> Repos[Repository abstractions]
    Repos --> EF[EF Core and Npgsql]
    EF --> PG[(PostgreSQL)]
```

The desktop references shared Contracts, Application summary models, and Domain display models. It no longer references Infrastructure and contains no DbContext, Npgsql, SQL, migration, or PostgreSQL connection configuration. Its base URL comes from Api:BaseUrl or Api__BaseUrl.

The independently runnable API is the composition root. It registers scoped repositories and application services, a DbContext factory, the PostgreSQL provider, safe error middleware, the versioned endpoint group, and runtime OpenAPI generation. OpenAPI is served at /openapi/v1.json.

## Responsibilities

- Contracts defines the request and response JSON shared by API and desktop.
- Domain holds student, equipment, borrowing, and date rules.
- Application services coordinate registration, updates, eligibility, checkout, return, and search through repository interfaces.
- Infrastructure contains EF Core mappings, PostgreSQL migrations, and repositories.
- API validates HTTP syntax and query values, maps contracts to application calls, and returns contract status codes.
- Desktop sends asynchronous HTTP requests, maps contract responses to existing view state, refreshes after writes, and displays connection, client-error, server-error, and unknown-outcome feedback.

## Database and transactions

The API uses AddDbContextFactory with a singleton factory lifetime and scoped repository/application services. Each repository operation creates and disposes its own DbContext. Existing PostgreSQL migrations remain in Infrastructure; the API applies them at startup by default. API sample seeding is disabled by default so a clean database remains available for controlled setup.

Multi-item checkout revalidates the student and each selected equipment row inside one transaction. The PostgreSQL implementation locks rows in stable ID order, checks eligibility, current active count, and availability, saves all changes, and commits once. Unique and foreign key constraints preserve data integrity. If commit acknowledgement is lost, the repository uses a fresh context to inspect state and distinguishes known not-committed from unknown outcome. The API does not claim rollback when state cannot be determined.

Return updates the borrowing status, actual return date, and equipment availability transactionally. Student and equipment foreign keys restrict deletion so history remains connected.

## Validation and errors

The HTTP layer rejects invalid JSON types, missing required fields, unsupported query parameters, malformed dates, repeated equipment IDs, and protected update properties. Application services enforce business rules, and PostgreSQL constraints remain authoritative for uniqueness and relationships.

Errors use { code, message }. The API returns 400 for invalid requests, 404 for missing resources, 409 for duplicate or business conflicts, and a safe 500 for unexpected failures. Error responses do not contain stack traces or credentials. The desktop shows no response from an unreachable API separately from an HTTP 500. A mutation with no response or an unknown commit outcome is not automatically retried; the desktop refreshes before the user retries.

## Configuration and operation

- API database connection: EQUIPMENT_BORROWING_CONNECTION_STRING or standard .NET connection-string configuration.
- Desktop API base URL: Api:BaseUrl or Api__BaseUrl.
- API startup migration switch: Database:ApplyMigrationsOnStartup; set false only for controlled diagnostics such as T08.
- API seed switch: Database:SeedSampleData; false by default.
- Acceptance seed and fault scripts operate only on an explicitly named _test database.

