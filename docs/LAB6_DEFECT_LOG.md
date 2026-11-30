# Lab 6 Defect and Retest Log

- **Student:** Ted Emmanuel M. Balaba (2024301390)
- **Assessment date:** 2026-11-30
- **Overall finding:** No product defect remained in the executed regression suite. The first baseline failure and the initial edge-case failures were test-oracle or test-harness defects; each was corrected and retested without weakening the relevant assertions.

| ID | Affected test / relation | Expected | First observed | Diagnosis | Correction and retest |
| --- | --- | --- | --- | --- | --- |
| DL6-01 | Existing PostgreSqlIntegrationTests duplicate-registration assertions; BR-01/05; API-04/08 | Duplicate registration throws the specific conflict exception derived from InvalidOperationException. | Baseline run: 28 passed, 1 failed. Assert.Throws<InvalidOperationException> rejected the correctly thrown BusinessRuleConflictException because xUnit exact-type assertion was used. | Test assertion was broader and less precise than the API/domain contract. No product defect. | Updated assertions to require BusinessRuleConflictException. Targeted PostgreSQL test passed; final full regression passed. |
| DL6-02 | TC6-E03 protocol response oracle; API error mapping | A syntactically valid request with blank fields or an invalid date returns 400 with the API's validation code. | Initial test expected invalid_request; middleware returned validation_error. | Test expected the wrong published error category. | Asserted validation_error and retained the 400 and database-unchanged checks. Final full regression passed. |
| DL6-03 | TC6-E07b controlled server failure; API-11 / BR-15/18 | Reach the database trigger after an insert and receive safe HTTP 500. | Initial checkout request had only one item; API-11 correctly rejected it with 400 before the trigger. | Test setup violated the multi-item endpoint's minimum of two items. | Added EQ-002 and EQ-006 so the trigger runs after the first insert attempt. Focused retest passed; fresh PostgreSQL state remained unchanged. |
| DL6-04 | TC6-E07c response-loss handler; client unknown-outcome mapping | Simulate a committed API write whose successful response is lost; send exactly once. | Initial forwarding handler tried to send the same HttpRequestMessage twice, causing InvalidOperationException before the API client classified the transport result. | The test-only forwarding handler reused a message already marked as sent by the outer HttpClient. | Clone request headers/content before forwarding. Retest proved the API write committed, the desktop client raised ApiOutcomeUnknownException, and the test counted one send. |
| DL6-05 | TC6-E08 process restart; BR-11 | Persist and read a checkout with a due date later than the API's current local date. | Initial harness used the historical fixed fixture due date with a newly launched production-clock API process; API correctly returned 400. | The automated fixture clock and separately launched process clock were intentionally different. | Used local today plus two days for the real process test. Restart retest passed and fresh database/API reads confirmed all rows. |
| DL6-06 | Lab 6 manual reset utility readback | After resetting the disposable fixture, a fresh psql query should read the new data. | The SQL reset completed, but the follow-up psql process rejected an empty PGSSLMODE value restored by the helper script. | The utility restored an empty environment variable as a literal empty setting instead of leaving the option unset. This was a test-utility environment issue, not a database or application defect. | Changed restoration to remove empty process variables. Re-ran the reset utility and the fresh psql query; the 4/7/4 counts and all fixed D-relative dates were returned successfully. |

## Final regression

The complete test project ran after the corrections: **53 passed, 0 failed, 0 skipped**. The retained result is docs/evidence/lab6/test-results/lab6-full.trx. No test was disabled and no assertion was removed to obtain the passing result.

## Unresolved product defects

None identified by the executed automated suite. MA6-01 and MA6-02 passed with the human observations recorded in docs/LAB6_MANUAL_ACCEPTANCE.md; their results are based on those observations, not source inspection.
