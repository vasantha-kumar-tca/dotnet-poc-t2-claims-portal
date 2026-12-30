# ClaimTrack — Functional PRD

| | |
|---|---|
| **Status** | Draft v1.0, for review |
| **Owner** | Vasantha Kumar |
| **Last updated** | 2026-12-30 |
| **Related** | [Database ER diagram](../db/er-diagram.md) |

---

## 1. Overview

ClaimTrack is an internal tool for a healthcare provider's billing team. It tracks medical claims sent to insurers (payers), records the denials payers send back, supports appeals, and reports on denial rates and accounts receivable (A/R).

### Problem

Denied claims can be appealed only until a deadline, and unpaid balances get harder to follow as they age. The billing team needs one place to see which claims need attention, act on them in time, and see which payers deny the most and owe the most.

### Goals

- Billers can see their open claims in order of urgency and take each one to an outcome.
- Every denial has a visible appeal deadline, and its appeal history is kept.
- Supervisors can maintain payers, oversee all claims, and report on denials and A/R.
- As a proof of concept, show each technology in the stack with the smallest feature that demonstrates it. Breadth of functionality is not a goal.

The PoC is complete when the acceptance criteria in section 5 pass on an application run from a clean clone.

### In scope

- Payer administration
- Claims list with status updates
- Creating claims (screen and API)
- Editing and deleting claims (API only)
- Work queue with claim detail
- Denial and appeal recording
- Sign-in with role-based access
- Denial and A/R reports with export
- Adding patients through the API

### Out of scope (non-goals)

- Electronic claim submission or remittance (EDI)
- Payment posting and adjustments
- Patient registration screens
- Access for insurers or patients (internal users only)
- Real patient data (all data is synthetic)

---

## 2. Users and roles

| Role | Description |
|---|---|
| **Biller** | Billing staff member who works the claims assigned to them |
| **Supervisor** | Billing team lead; can do everything a Biller can, plus administration and reports |

Each user has one role.

### Permissions

| Action | Biller | Supervisor |
|---|:-:|:-:|
| Work queue and claim detail (F4) | Own claims | All claims |
| Mark paid, create denial, appeal, record outcome (F4, F5) | Own claims | All claims |
| Create a claim (F9) | Assigned to self | Assigned to any active user |
| Write off a claim | — | ✅ |
| Payer admin, including delete (F1) | — | ✅ |
| Claims grid and in-place status update (F2, F3) | — | ✅ |
| Reports and export (F7) | — | ✅ |
| Add a patient through the API (F8) | — | ✅ |
| Edit or delete a claim through the API (F10) | — | ✅ |

"Own claims" are the claims assigned to that Biller.

---

## 3. User journeys

**Work a denied claim (Biller)**
1. Sign in and open the work queue. Denied claims with the nearest appeal deadline are at the top (F6, F4).
2. Open a claim and review its denials and appeals (F4).
3. File an appeal before the deadline. The claim becomes Appealed (F5).
4. When the payer replies, record the outcome. Won makes the claim Paid. Lost makes it Denied again, and it can be appealed again until the original deadline (F5).

**Record the payer's decision on a submitted claim (Biller)**
1. Open the claim from the work queue (F4).
2. If the payer paid, mark the claim Paid with the paid amount. If the payer refused, create a denial, and the appeal deadline is set automatically (F4, F5).

**Create a claim (Biller or Supervisor)**
1. Choose **New claim**, search for the patient and complete the form (F9).
2. Save. The claim gets its number, its detail opens, and it appears in the assigned user's work queue (F9, F4).

**Oversee claims and payers (Supervisor)**
1. Filter and group the claims grid, and export it if needed (F3).
2. Mark a claim Paid or write it off without leaving the grid (F2).
3. Add or edit payers, and deactivate those no longer in use (F1).

**Review performance (Supervisor)**
1. Run the denial rate report for a date range and the A/R aging report as of a date (F7).
2. Export either report to Excel or PDF (F7).

---

## 4. Claim lifecycle

| Status | Meaning |
|---|---|
| **Submitted** | Sent to the payer, awaiting a decision |
| **Denied** | The payer refused payment |
| **Appealed** | An appeal against the denial has been filed |
| **Paid** | Payment received (final) |
| **WrittenOff** | Balance closed as uncollectable (final) |

### Allowed changes

```mermaid
stateDiagram-v2
    [*] --> Submitted : claim created
    Submitted --> Paid
    Submitted --> Denied : denial recorded
    Denied --> Appealed : appeal filed
    Denied --> WrittenOff : Supervisor only
    Appealed --> Paid : appeal won
    Appealed --> Denied : appeal lost
    Paid --> [*]
    WrittenOff --> [*]
```

| From | To | Who | Input required |
|---|---|---|---|
| Submitted | Paid | Biller, Supervisor | Paid amount |
| Submitted | Denied | Biller, Supervisor | Denial details (F5) |
| Denied | Appealed | Biller, Supervisor | Appeal details (F5) |
| Denied | WrittenOff | Supervisor | — |
| Appealed | Paid | Biller, Supervisor | Appeal outcome "Won", paid amount |
| Appealed | Denied | Biller, Supervisor | Appeal outcome "Lost" |

Any other change is rejected with a message. Paid and WrittenOff can't be changed.

The paid amount must be greater than 0 and no more than the billed amount.

Marking a claim Paid means it is settled. Any difference from the billed amount is not collected, so the balance becomes 0.

---

## 5. Features

| Feature | Used through |
|---|---|
| F1 Payer admin | Server-rendered screen, API |
| F2 Status update, F3 Claims grid | Server-rendered screen |
| F4 Work queue and detail, F5 Denials and appeals | Angular app |
| F6 Sign-in and roles | All screens and the API |
| F7 Reports | Screen with charts and export |
| F8 Add a patient | API only |
| F9 Create a claim | Angular app, API |
| F10 Edit and delete a claim | API only |

### F1. Payer admin

Supervisors maintain the list of payers.

| ID | Requirement |
|---|---|
| F1.1 | List payers with code, name, type, phone, appeal window and active flag. |
| F1.2 | Create a payer. |
| F1.3 | Edit a payer. |
| F1.4 | Fields: code (required, max 10, unique), name (required, max 100, unique), type (Commercial, Medicare, Medicaid or Other), phone (optional), appeal window in days (1–365, default 60), active. |
| F1.5 | Validation errors appear next to the field before the form is submitted, and again if the server rejects it. |
| F1.6 | If another user saved the same payer after it was opened, the save or delete is refused and the user is asked to reload. |
| F1.7 | Delete a payer that has no patients or claims. Otherwise the delete is refused, and the user is told to deactivate the payer instead. |

**Acceptance:** A Supervisor can add a payer, see it in the list, edit it and see the change. A duplicate code shows an error on the code field.

### F2. Claim status update without page reload

| ID | Requirement |
|---|---|
| F2.1 | In the claims list, a Supervisor can mark a Submitted claim as Paid or a Denied claim as WrittenOff. An Appealed claim is closed only by recording the appeal outcome (F5.4). |
| F2.2 | The change is saved without reloading the page, and only that claim's row is refreshed. |
| F2.3 | If the change isn't allowed, or the save fails, a message is shown and the row keeps its previous status. |
| F2.4 | Marking a claim as Paid asks for the paid amount. |

**Acceptance:** Marking a Submitted claim as Paid with a valid amount updates the row in place, and the page doesn't reload. An Appealed claim offers no status change in the grid.

### F3. Claims grid

| ID | Requirement |
|---|---|
| F3.1 | Show all claims with claim number, patient name, payer, service date, submitted date, billed, paid, balance (section 7), status and assigned user. |
| F3.2 | Paging with 20, 50 or 100 rows per page. Only the current page is fetched from the server. |
| F3.3 | Sort by any column; filter by status, payer and submitted date range. |
| F3.4 | Group by payer or status, with billed and balance totals per group. |
| F3.5 | Export the current filtered view to Excel. |

**Acceptance:** With 500 claims, moving to page 3 loads only that page's rows, and filtering by one payer shows only that payer's claims.

### F4. Work queue and claim detail

| ID | Requirement |
|---|---|
| F4.1 | A Biller sees the open claims (Submitted, Denied, Appealed) assigned to them. A Supervisor sees all open claims. |
| F4.2 | Order: Denied claims by nearest appeal deadline first, then other claims oldest first. |
| F4.3 | Filter by status and payer; search by claim number or patient name. Results are paged. |
| F4.4 | Denied claims whose appeal deadline has passed are visibly flagged. |
| F4.5 | Opening a claim shows its detail: claim number, patient (name, MRN, date of birth), payer, dates, billed, paid, balance, status and assigned user. |
| F4.6 | The detail lists the claim's denials (newest first), each with its appeals (newest first). |
| F4.7 | The detail offers only the actions allowed for the claim's status and the user's role. |

**Acceptance:** A Biller signed in sees only their open claims. Opening one shows its denials, and Paid claims never appear.

### F5. Create and appeal a denial

| ID | Requirement |
|---|---|
| F5.1 | **Create denial** on a Submitted claim: reason code (required, e.g. CO-16), denied date (required, not before the submitted date, not in the future), denied amount (required, greater than 0 and no more than billed) and a note (optional). The claim becomes Denied. |
| F5.2 | The appeal deadline is set when the denial is created: denied date + the payer's appeal window. It's shown read-only. |
| F5.3 | **Appeal** a Denied claim: appeal date (required, defaults to today, not before the denied date and not in the future, no later than the appeal deadline) and appeal note (required, 10–2000 characters). The claim becomes Appealed, and the appeal outcome is Pending. A denial can be appealed again after a lost appeal, with only one appeal Pending at a time. |
| F5.4 | **Record outcome** on an Appealed claim: Won (paid amount required, see section 4; the claim becomes Paid) or Lost (the claim becomes Denied). Losing an appeal doesn't extend the appeal deadline, so another appeal is possible only until the original deadline. |
| F5.5 | Errors appear next to each field as the user types, and Save is disabled while the form is invalid. |

**Acceptance:** Creating a denial moves the claim to Denied with the correct deadline. An appeal dated after the deadline is rejected. After a lost appeal, a second appeal within the deadline is accepted, and the claim detail shows both.

### F6. Login and role-restricted actions

| ID | Requirement |
|---|---|
| F6.1 | Users sign in with a username and password. |
| F6.2 | A failed sign-in shows a generic "invalid username or password" message. |
| F6.3 | The session expires after 60 minutes, and the user must sign in again. |
| F6.4 | Users can sign out. |
| F6.5 | Pages and actions the user's role doesn't allow are hidden, and are also refused if attempted directly. |

**Acceptance:** A Biller can't open the reports page or write off a claim, even by entering the address directly.

### F7. Reports

Supervisors only.

| ID | Requirement |
|---|---|
| F7.1 | **Denial rate by payer** for a chosen date range: per payer, claims submitted, claims denied, denial rate % and rank (highest rate first), shown as a table and a bar chart. |
| F7.2 | **A/R aging** as of a chosen date: per payer, open balance in the buckets 0–30, 31–60, 61–90, 91–120 and over 120 days, with a total and the payer's share of the overall balance, shown as a table and a stacked bar chart. |
| F7.3 | Each report can be exported to **Excel** (the table data) and **PDF** (title, filters used, table and date generated). |

**Acceptance:** The totals in the export match what's on screen for the same filters.

### F8. Add a patient (API only)

| ID | Requirement |
|---|---|
| F8.1 | A patient can be added through the API: MRN (required, unique), first and last name (required), date of birth (required, not in the future), gender (M, F or U), payer (required, must exist) and member ID. |
| F8.2 | Invalid input returns a clear error for each field. |

There's no screen for this.

**Acceptance:** A Supervisor adds a patient, who can then be chosen for a new claim. A duplicate MRN returns an error on the MRN field.

### F9. Create a claim

| ID | Requirement |
|---|---|
| F9.1 | From the work queue, **New claim** opens a form: patient (required, searched by name or MRN), payer (required, active payers only, defaults to the patient's primary payer), service date (required, not in the future), submitted date (required, defaults to today, not before the service date, not in the future) and billed amount (required, greater than 0). |
| F9.2 | A Supervisor also chooses the assigned user (required, an active Biller or Supervisor). A claim created by a Biller is assigned to that Biller. |
| F9.3 | The server assigns the claim number (`CLM-` followed by 6 digits, next in sequence). The new claim starts as Submitted with a paid amount of 0. |
| F9.4 | Errors appear next to each field as the user types, and Save is disabled while the form is invalid. The server checks the same rules and returns an error for each invalid field. |
| F9.5 | After saving, the new claim number is shown and the claim's detail opens. |
| F9.6 | Claims can also be created through the API with the same rules. |

**Acceptance:** A Biller creates a claim. It gets the next claim number, appears in their work queue as Submitted, and is assigned to them. A submitted date before the service date is rejected.

### F10. Edit and delete a claim (API only)

| ID | Requirement |
|---|---|
| F10.1 | Edit a Submitted claim's patient, payer, dates, billed amount and assigned user (an active Biller or Supervisor), with the same validation as F9. |
| F10.2 | Delete a Submitted claim. |
| F10.3 | If another user saved the same claim after it was opened, the save or delete is refused and the user is asked to reload. |

There's no screen for this.

**Acceptance:** Editing a Submitted claim saves the new values. Editing or deleting a claim in any other status is refused. Saving or deleting a claim that another user has changed since it was opened is refused.

---

## 6. Shared rules

| Area | Rule |
|---|---|
| Validation | The server checks every rule, even when the screen has already checked it. Errors name the field they belong to. |
| Permissions | The server enforces every restriction in section 2. Hiding an action on screen is not enough. |
| Edit conflicts | Saving or deleting a payer or claim is refused if another user saved the same record after it was opened. The user is asked to reload. |
| Dates | "Today" is the current date in the billing team's time zone (India), wherever the server runs. This applies to date checks, default dates and overdue flags. |
| Money | Amounts have at most 2 decimal places. |
| Related changes | A denial or appeal and the claim status change it causes are saved together, or not at all. |

---

## 7. Balance and report definitions

| Measure | Definition |
|---|---|
| Balance | Billed − paid for claims in Submitted, Denied or Appealed; 0 for claims in Paid or WrittenOff |
| Claims submitted | Claims whose submitted date falls in the range |
| Claims denied | Of those, claims with at least one denial |
| Denial rate % | Claims denied ÷ claims submitted × 100 |
| Open balance | The total balance of claims in Submitted, Denied or Appealed |
| Age (days) | As-of date − submitted date |
| As-of date | Sets the age of each claim and leaves out claims submitted later. Status and paid amount are always the current ones, because their history isn't stored. |

---

## 8. Seed data

All synthetic:
- 8 payers across the four payer types
- About 150 patients
- **500 claims** with submitted dates over the past 12 months, either Submitted or Paid
- No denials or appeals; they are created in the app
- Users: 2 Billers and 1 Supervisor, with claims spread across the two Billers

---

## 9. Release plan

| Week | Demo | Features |
|---|---|---|
| 1 | 24 Dec 2026 | Database and seed data; API for payers (F1), claims (F9, F10) and report data (F7) |
| 2 | 31 Dec 2026 | Payer admin screens (F1), in-place status update (F2), claims grid (F3) |
| 3 | 8 Jan 2027 | Work queue and detail (F4), denials and appeals (F5), sign-in and roles (F6), create-claim screen (F9), add a patient and patient search (F8, F9.1) |
| 4 | 15 Jan 2027 | Report screens, charts and export (F7) |

**Role restrictions start in week 3.** Features delivered in weeks 1 and 2 are open to anyone who can reach the application until sign-in (F6) is in place.

---

## 10. Decisions

The owner accepted these decisions on 2026-12-30, and the rules above reflect them.

| # | Status | Question | Decision |
|---|---|---|---|
| P1 | Accepted | Can the claims grid mark an Appealed claim as Paid? | No. That would leave the appeal without an outcome, so it goes through "Record outcome" (F5.4). |
| P2 | Accepted | What paid amounts are valid? | Greater than 0 and no more than billed. The user enters the amount wherever a claim is marked Paid. |
| P3 | Accepted | What balance does a closed claim show? | 0, so the claims grid and the A/R aging report agree. |
| P4 | Accepted | Who can delete a payer, or edit and delete a claim? | Supervisors only. Editing a claim can also reassign it to another user. |
| P5 | Accepted | Which denial and appeal dates are valid? | A denial can't be dated before the claim was submitted. An appeal can't be dated before its denial or in the future. |
| P6 | Accepted | Who can a claim be assigned to? | Any active Biller or Supervisor. |
| P7 | Accepted | When are adding a patient and patient search delivered? | Week 3, with the create-claim screen that needs them. |
