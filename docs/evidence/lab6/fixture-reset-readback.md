# Fixed Lab 6 Fixture Reset Readback

- **Date:** 2026-11-30 (Asia/Manila)
- **Database:** disposable equipment_borrowing_test, loopback-only PostgreSQL 18
- **Procedure:** Ran scripts/Reset-Lab6-TestDatabase.ps1 after the manual checks, against the test database only; then queried through psql.

| Students | Equipment | Borrowings |
| ---: | ---: | ---: |
| 4 | 7 | 4 |

The four borrowing dates matched D = 2026-11-15: ST-100/EQ-001 borrowed 2026-11-06, due 2026-11-14; ST-100/EQ-003 borrowed 2026-11-07, due 2026-11-17, returned 2026-11-13; ST-300/EQ-004 and EQ-005 borrowed 2026-11-08, due 2026-11-17. The SQL reset script and the C# test fixture therefore agree on the documented fixed-date data.
