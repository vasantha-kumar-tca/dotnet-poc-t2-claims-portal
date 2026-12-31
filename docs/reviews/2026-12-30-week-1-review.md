# Week 1 review: database and API

| | |
|---|---|
| **Date** | 2026-12-30 |
| **Reviewed** | Branch `feature/week-1-api` at commit `4a53065` |
| **Scope** | `backend/src`, `backend/tests`, `db/` and the docs, against the week 1 scope in the [functional PRD](../requirements/functional-prd.md) |
| **Prepared by** | Claude Code (AI-assisted), at the developer's request |
| **Status** | 13 findings fixed, 1 accepted (finding 9), 1 deferred (finding 3) |

## Summary

The API was close to ready for the week 1 pull request. Three things had to be fixed first: README steps that failed from a clean clone, claim requests that didn't report every invalid field, and no tests for the services, controllers or stored procedures. The review found no data loss, SQL injection or wrong report totals.

| | At review | After the fixes |
|---|---|---|
| Build warnings | 0 | 0 |
| Unit tests | 41 passed | 43 passed |
| Integration tests | 12 passed, none using a database | 11 passed, none using a database (one empty test was deleted) |

## How it was checked

- The code, scripts and docs were read in full, and the build and tests were run.
- The API was run against a temporary database built from the `db/` scripts, which was then removed.
- Findings marked "by reading" were confirmed in the code. The others were reproduced.
- The fixes were also checked with 41 integration tests against a temporary database on LocalDB (SQL Server 2025). All passed. They were then removed, because integration tests are planned for the week of 4 January 2027. Commit `a974634` has them.

## Findings

File names refer to the code at the reviewed commit.

### Must fix

| # | Where | Problem | Resolution |
|---|---|---|---|
| 1 | `README.md` | The steps used `frontend/claimtrack-ui`, which isn't in the repository, so they failed from a clean clone. | Fixed. Steps removed, with a note that the Angular app arrives in week 3. |
| 2 | `ClaimRequestRules.cs`, `ClaimService.cs` | F9.4 asks for an error for each invalid field. Date and amount rules were skipped if a required field was missing, and only the first unknown ID was reported. | Fixed. Each rule is attached to its field, and the patient, payer and user are checked together. |
| 3 | `backend/tests` | Nothing tested the services, controllers or stored procedures. Removing the row version check would not have failed any test (by reading). | Deferred. Integration tests are planned for the week of 4 January 2027. Until then, no automated test covers these. |

### Should fix

| # | Where | Problem | Resolution |
|---|---|---|---|
| 4 | `03-Patients.sql`, `04-Claims.sql` (seed) | The date of birth constraint and the seed data used the database server's date, not the date in India. | Fixed. The seed uses India's date, and the constraint was removed. See [Decisions](#decisions). |
| 5 | `CreatePayerRequest.cs`, `UpdatePayerRequest.cs` | Payer code and phone are `varchar`, so characters they can't store were saved as `?`. | Fixed. Only unaccented letters, digits, spaces and common symbols are accepted. |
| 6 | `ClaimListItem.cs` | Balance was calculated in C#, so SQL Server couldn't sort by it or total it, as F3.3 and F3.4 need in week 2 (by reading). | Fixed. The list query calculates it. |
| 7 | `ClaimListItem.cs` | List rows had no version, so an in-place update couldn't tell that a row was out of date (by reading). | Fixed. Each row includes `rowVersion`. |
| 8 | `README.md` | `sqlcmd` wasn't listed, the database step came after running the app, and the LocalDB version wasn't checked (by reading). | Fixed. |

### Minor

| # | Where | Problem | Resolution |
|---|---|---|---|
| 9 | `ClaimService.cs` | A payer or user deactivated between the check and the save still gets the claim (by reading). | Accepted. See [Decisions](#decisions). |
| 10 | Request bodies | Unreadable JSON values gave errors with .NET type names and keys such as `$.serviceDate`. | Fixed for every endpoint in `InvalidJsonErrors.cs`. |
| 11 | `PayerService.cs` | Phone wasn't trimmed, so spaces were saved as a phone number. | Fixed. A blank phone is saved as null. |
| 12 | `01-usp_Claims_GetWorkQueue.sql` | Search treated `%`, `_` and `[` as wildcards. A page past the end has no total. | Search fixed. The missing total is documented in the procedure, for the week 3 code that calls it. |
| 13 | `UnitTest1.cs` (both test projects) | Empty tests that always passed. | Fixed. Deleted. |
| 14 | Test project files | Two indirect packages had high-severity advisories. | Fixed. Test packages updated; none are reported now. |
| 15 | `PayersController.cs`, `README.md` | Swagger showed the wrong 409 type for editing a payer, and the README status was out of date. | Fixed. |

## Areas with no other problems

- **Concurrency:** the 400, 404, 409, 412 and 428 responses matched their documentation. With 15 simultaneous edits of one payer, one succeeded and 14 got 412.
- **Status and balance:** the C# values matched the CHECK constraint, the filtered index and the procedures.
- **Reports:** the aging buckets added up to each total, and the overall total matched the open claims. Percentages can add up to 99.99 because of rounding.
- **Architecture and security:** project references follow the rules in `CLAUDE.md`. No secrets were found beyond the documented demo sign-ins, and nothing blocks adding sign-in.

## Decisions

- **Date of birth (finding 4):** "today" is decided by the application's `BusinessTimeZone` setting, so the check belongs in `ClaimTrack.Services`, not in a CHECK constraint.
- **Deactivated during a save (finding 9):** accepted, because the result is the same as deactivating the payer or user just after the save. Preventing it would mean locking both rows.
- **Balance rule (finding 6):** the rule is in both `ClaimBalance` and the claims list query. Until the integration tests are written, no test checks that they agree. A computed column would keep it in one place, but every existing database would have to be updated before the app could run.

## Follow-up

- [ ] Week of 4 January 2027: write the integration tests (finding 3). Cover the 404, 409 and 412 responses, duplicate payers, report totals, and that the list and detail balances agree.
- [ ] Week 3: adding a patient must check that the date of birth isn't in the future. Nothing checks it until then.
- [ ] Week 3: the work queue API must handle a page past the end, which returns no total.
- [ ] Consider adding the payer code and phone character limit to F1.4 in the PRD.

Databases built before these changes still have the old date of birth constraint and work queue procedure. Rebuild them with the steps in [db/README.md](../../db/README.md).

## Open questions

1. Should a Submitted claim stay editable after its payer is deactivated? F10.1 currently refuses any edit until the payer is changed.
2. Can a claim have more than one denial? The PRD allows a denial only from Submitted, and a claim never returns there, but F4.6 and the "latest denial" logic assume several.
3. Are gender and member ID required for a patient? F8.1 doesn't say, but the database requires both.
4. Should there be an earliest allowed service date? The API accepts `0001-01-01`.
