# Demonstration Guide

This walkthrough demonstrates the desktop workflow, the independent API, and PostgreSQL persistence. It uses one running API process shared by the desktop and any direct HTTP client.

## Prepare the application

1. Start PostgreSQL and create a database and role for the demonstration.
2. In an API terminal at the repository root, set the connection string and run the API:

   ```powershell
   $env:EQUIPMENT_BORROWING_CONNECTION_STRING = "Host=localhost;Port=5432;Database=equipment_borrowing;Username=<user>;Password=<local-password>"
   $env:Database__SeedSampleData = "true"
   dotnet run --project EquipmentBorrowing.Api
   ```

   The API applies migrations on startup. The sample rows are inserted only when all three tables are empty. Omit `Database__SeedSampleData` to keep an empty database.

3. In a second terminal, start the desktop:

   ```powershell
   $env:Api__BaseUrl = "http://localhost:5080/"
   dotnet run --project EquipmentBorrowing.Desktop
   ```

4. Confirm the API is available at `http://localhost:5080/openapi/v1.json` and the desktop has loaded the equipment and student lists.

For repeatable acceptance data, use an isolated disposable database ending in `_test` and follow the reset procedure in [database-testing.md](database-testing.md). Do not reset a normal development database.

## Demonstrate the desktop workflows

1. **Equipment:** open the catalog and available-only list. Register an available item, edit its descriptive fields, and show that availability is controlled by checkout and return.
2. **Students:** register a student, edit their name or contact information, and change borrowing eligibility. Show that restriction blocks a new checkout while an existing item can still be returned; then enable borrowing again.
3. **Single checkout:** select an eligible student and an available item, choose a future return date, and submit. Confirm the item becomes unavailable and a new active borrowing appears.
4. **Multi-item checkout:** select two available items for an eligible student and submit together. Confirm both borrowings appear and both items become unavailable.
5. **Return:** select an active borrowing and return it. Confirm it leaves the active list, the item becomes available, and the returned record remains in history.
6. **Histories and search:** load history by student and by equipment. Search borrowings by student number, student name, or equipment name; filter by status, sort by date in either direction, and clear the criteria.

## Demonstrate the independent API boundary

Use a separate PowerShell terminal while the API and desktop are running. This GET confirms that the API works without UI interaction:

```powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/v1/equipment"
```

To create a record independently, choose a new equipment identifier for each run:

```powershell
$body = @{
    equipmentCode = "EQ-DEMO-200"
    name = "Demonstration speaker"
    description = "Created through a separate HTTP client"
} | ConvertTo-Json

Invoke-RestMethod -Method Post `
    -Uri "http://localhost:5080/api/v1/equipment" `
    -ContentType "application/json" `
    -Body $body
```

Refresh the desktop and confirm the new item appears. Verify it in PostgreSQL with a fresh connection if demonstrating persistence. API responses and screenshots alone do not prove database state.

## Demonstrate safe failure behavior

Use only a disposable `_test` database for fault injection. The automated regression suite already exercises transaction rollback and response-loss behavior using real PostgreSQL; see [the test execution record](test-execution-record.md). The manual acceptance record separately captures desktop responsiveness, API unavailability and recovery, and refresh after an independent API write.
