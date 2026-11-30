# MA6-01 PostgreSQL Read During API Stop

- **Date:** 2026-11-30 (Asia/Manila)
- **Server:** Isolated PostgreSQL 18 on 127.0.0.1:55432
- **API:** Process on 127.0.0.1:5080 was stopped for the manual unreachable-API observation.

An independent psql connection read the database while the API process was stopped:

| Students | Equipment | Borrowings |
| ---: | ---: | ---: |
| 4 | 7 | 4 |

Relevant equipment state was EQ-001 unavailable, EQ-002 available, and EQ-006 available. This is a read-only state snapshot. The student subsequently reported that the desktop displayed “Could not be reached” while the API was stopped; the full observation is recorded in docs/LAB6_MANUAL_ACCEPTANCE.md.
